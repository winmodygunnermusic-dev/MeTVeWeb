using System;
using System.Web.Services;

[WebService(Namespace = "http://metve.tv/services")]
[WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
public class ChannelService : WebService
{
    [WebMethod]
    public string CreateChannel(string name)
    {
        var id = MeTVeRepository.SaveChannel(name, String.Empty, String.Empty, "Live", false);
        return "OK:" + id;
    }
}
