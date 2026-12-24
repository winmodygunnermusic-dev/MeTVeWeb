using System;
using System.Collections.Generic;

public static class ChannelRepository
{
    public static IList<Channel> GetAllChannels()
    {
        return MeTVeRepository.GetChannels();
    }

    public static int CreateChannel(string name, string streamUrl, string sourceType)
    {
        return MeTVeRepository.SaveChannel(name, String.Empty, streamUrl, sourceType, false);
    }
}
