using System.Net.Http;

#if !MVC5
using Microsoft.Extensions.Configuration;
#endif

namespace OAuth2.Client.Models
{
	public class VKIDOptions: Options
	{
#if !MVC5
		public VKIDOptions(IConfigurationSection cfg)
			: base(cfg)
		{
			UsePublicInfo       = !"false".Equals(cfg["usePublicInfo"], StringComparison.OrdinalIgnoreCase);
		}

		protected override PKCEMode GetPKCEMode(IConfigurationSection cfg)
		{
			return PKCEMode.Required;
		}
#endif

		public VKIDOptions(string clientID, string clientSecret, string scope, string redirectURI, bool usePublicInfo)
			: base(clientID, PKCEMode.Required, clientSecret, scope, redirectURI)
		{
			UsePublicInfo       = usePublicInfo;
		}

		internal VKIDOptions(string clientID, string clientSecret, string scope, string redirectURI, HttpMessageHandler testHandler)
			: base(clientID, PKCEMode.Required, clientSecret, scope, redirectURI, testHandler)
		{
			UsePublicInfo		= false;
		}

		public bool UsePublicInfo		{ get; }
	}
}
