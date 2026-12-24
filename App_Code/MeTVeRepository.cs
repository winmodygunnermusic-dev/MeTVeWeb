using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

public class Channel
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string StreamUrl { get; set; }
    public string SourceType { get; set; }
    public bool IsLive { get; set; }
    public bool IsNostalgiaMode { get; set; }
}

public class ProgramItem
{
    public int Id { get; set; }
    public string ChannelName { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string Category { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }
}

public class SchedulerAlert
{
    public string ChannelName { get; set; }
    public string Message { get; set; }
}

public static class MeTVeRepository
{
    private static string GetConnectionString()
    {
        var setting = ConfigurationManager.ConnectionStrings["MeTVeDb"];
        if (setting == null || String.IsNullOrWhiteSpace(setting.ConnectionString))
            throw new InvalidOperationException("The MeTVeDb connection string is not configured.");
        return setting.ConnectionString;
    }

    public static List<Channel> GetChannels()
    {
        List<Channel> channels = new List<Channel>();
        using (SqlConnection conn = new SqlConnection(GetConnectionString()))
        {
            conn.Open();
            SqlCommand cmd = new SqlCommand("SELECT Id, Name, Description, StreamUrl, SourceType, IsLive, IsNostalgiaMode FROM Channels ORDER BY Name", conn);
            SqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                channels.Add(MapChannel(reader));
            }
        }
        return channels;
    }

    public static List<Channel> GetFeaturedChannels()
    {
        List<Channel> channels = new List<Channel>();
        using (SqlConnection conn = new SqlConnection(GetConnectionString()))
        {
            conn.Open();
            SqlCommand cmd = new SqlCommand("SELECT TOP 6 Id, Name, Description, StreamUrl, SourceType, IsLive, IsNostalgiaMode FROM Channels ORDER BY LastUpdatedUtc DESC", conn);
            SqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                channels.Add(MapChannel(reader));
            }
        }
        return channels;
    }

    public static List<Channel> GetLiveChannels()
    {
        List<Channel> channels = new List<Channel>();
        using (SqlConnection conn = new SqlConnection(GetConnectionString()))
        {
            conn.Open();
            SqlCommand cmd = new SqlCommand("SELECT Id, Name, Description, StreamUrl, SourceType, IsLive, IsNostalgiaMode FROM Channels WHERE IsLive = 1 ORDER BY Name", conn);
            SqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                channels.Add(MapChannel(reader));
            }
        }
        return channels;
    }

    public static Channel GetChannel(string id)
    {
        int channelId;
        if (!Int32.TryParse(id, out channelId)) return null;
        using (SqlConnection conn = new SqlConnection(GetConnectionString()))
        {
            conn.Open();
            SqlCommand cmd = new SqlCommand("SELECT TOP 1 Id, Name, Description, StreamUrl, SourceType, IsLive, IsNostalgiaMode FROM Channels WHERE Id=@id", conn);
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = channelId;
            SqlDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapChannel(reader);
            }
        }
        return null;
    }

    public static List<ProgramItem> GetPrograms()
    {
        return GetProgramsWindow(DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(1));
    }

    public static List<ProgramItem> GetProgramsWindow(DateTime fromUtc, DateTime toUtc)
    {
        List<ProgramItem> programs = new List<ProgramItem>();
        using (SqlConnection conn = new SqlConnection(GetConnectionString()))
        {
            conn.Open();
            SqlCommand cmd = new SqlCommand(@"SELECT p.Id, c.Name AS ChannelName, p.Title, p.Description, p.Category, p.StartTime, p.EndTime,
                                              DATEDIFF(minute, p.StartTime, p.EndTime) AS DurationMinutes
                                             FROM Programs p INNER JOIN Channels c ON p.ChannelId = c.Id
                                             WHERE p.StartTime >= @fromUtc AND p.StartTime < @toUtc
                                             ORDER BY p.StartTime", conn);
            cmd.Parameters.AddWithValue("@fromUtc", fromUtc);
            cmd.Parameters.AddWithValue("@toUtc", toUtc);
            SqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                programs.Add(new ProgramItem
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    ChannelName = Convert.ToString(reader["ChannelName"]),
                    Title = Convert.ToString(reader["Title"]),
                    Description = Convert.ToString(reader["Description"]),
                    Category = Convert.ToString(reader["Category"]),
                    StartTime = Convert.ToDateTime(reader["StartTime"]),
                    EndTime = Convert.ToDateTime(reader["EndTime"]),
                    DurationMinutes = Convert.ToInt32(reader["DurationMinutes"])
                });
            }
        }
        return programs;
    }

    public static List<SchedulerAlert> GetSchedulerAlerts()
    {
        List<SchedulerAlert> alerts = new List<SchedulerAlert>();
        using (SqlConnection conn = new SqlConnection(GetConnectionString()))
        {
            conn.Open();
            SqlCommand cmd = new SqlCommand(@"SELECT c.Name AS ChannelName,
                                             'Potential overlap near ' + CONVERT(varchar(16), p.StartTime, 120) AS Message
                                             FROM Programs p
                                             INNER JOIN Channels c ON p.ChannelId = c.Id
                                             WHERE EXISTS (
                                                 SELECT 1 FROM Programs p2
                                                 WHERE p2.ChannelId = p.ChannelId
                                                   AND p2.Id <> p.Id
                                                   AND p.StartTime < p2.EndTime
                                                   AND p.EndTime > p2.StartTime)
                                             ORDER BY c.Name", conn);
            SqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                alerts.Add(new SchedulerAlert
                {
                    ChannelName = Convert.ToString(reader["ChannelName"]),
                    Message = Convert.ToString(reader["Message"])
                });
            }
        }
        return alerts;
    }

    public static int SaveChannel(string name, string description, string streamUrl, string sourceType, bool isLive)
    {
        name = (name ?? String.Empty).Trim();
        description = (description ?? String.Empty).Trim();
        streamUrl = (streamUrl ?? String.Empty).Trim();
        sourceType = (sourceType ?? "Playlist").Trim();

        if (name.Length < 2 || name.Length > 120)
            throw new ArgumentException("Channel name must contain between 2 and 120 characters.", "name");
        if (description.Length > 500)
            throw new ArgumentException("Channel description cannot exceed 500 characters.", "description");
        if (streamUrl.Length > 1000)
            throw new ArgumentException("Stream URL cannot exceed 1000 characters.", "streamUrl");
        if (sourceType != "Live" && sourceType != "Playlist" && sourceType != "Scheduled")
            throw new ArgumentException("Unsupported channel source type.", "sourceType");

        using (SqlConnection conn = new SqlConnection(GetConnectionString()))
        {
            conn.Open();
            using (SqlTransaction transaction = conn.BeginTransaction(IsolationLevel.Serializable))
            {
                using (SqlCommand duplicate = new SqlCommand(
                    "SELECT COUNT(1) FROM dbo.Channels WITH (UPDLOCK, HOLDLOCK) WHERE Name = @name",
                    conn, transaction))
                {
                    duplicate.Parameters.Add("@name", SqlDbType.NVarChar, 120).Value = name;
                    if (Convert.ToInt32(duplicate.ExecuteScalar()) > 0)
                        throw new InvalidOperationException("A channel with that name already exists.");
                }

                int channelId;
                using (SqlCommand command = new SqlCommand(@"
INSERT INTO dbo.Channels
    (Name, Description, StreamUrl, SourceType, IsLive, IsNostalgiaMode, LastUpdatedUtc)
VALUES
    (@name, @description, @streamUrl, @sourceType, @isLive, 1, GETUTCDATE());
SELECT CAST(SCOPE_IDENTITY() AS int);", conn, transaction))
                {
                    command.Parameters.Add("@name", SqlDbType.NVarChar, 120).Value = name;
                    command.Parameters.Add("@description", SqlDbType.NVarChar, 500).Value =
                        String.IsNullOrEmpty(description) ? (object)DBNull.Value : description;
                    command.Parameters.Add("@streamUrl", SqlDbType.NVarChar, 1000).Value =
                        String.IsNullOrEmpty(streamUrl) ? (object)DBNull.Value : streamUrl;
                    command.Parameters.Add("@sourceType", SqlDbType.NVarChar, 40).Value = sourceType;
                    command.Parameters.Add("@isLive", SqlDbType.Bit).Value = isLive;
                    channelId = Convert.ToInt32(command.ExecuteScalar());
                }

                transaction.Commit();
                return channelId;
            }
        }
    }

    private static Channel MapChannel(SqlDataReader reader)
    {
        return new Channel
        {
            Id = Convert.ToInt32(reader["Id"]),
            Name = Convert.ToString(reader["Name"]),
            Description = Convert.ToString(reader["Description"]),
            StreamUrl = Convert.ToString(reader["StreamUrl"]),
            SourceType = Convert.ToString(reader["SourceType"]),
            IsLive = Convert.ToBoolean(reader["IsLive"]),
            IsNostalgiaMode = Convert.ToBoolean(reader["IsNostalgiaMode"])
        };
    }
}
