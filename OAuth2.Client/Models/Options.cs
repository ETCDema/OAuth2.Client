using System;
using System.Net.Http;


#if !MVC5
using Microsoft.Extensions.Configuration;
#endif

namespace OAuth2.Client.Models
{
	/// <summary>
	/// Options model for client
	/// </summary>
	public class Options
	{
		/// <summary>
		/// Create options by separate values
		/// </summary>
		/// <param name="clientID">Client ID for use in request</param>
		/// <param name="clientSecret">Client secret for use in service request</param>
		/// <param name="scope">Required service scope</param>
		/// <param name="redirectURI">Return from service URL after auth</param>
		public Options(string clientID, PKCEMode pkceMode, string clientSecret, string scope, string redirectURI)
		{
			ClientID            = clientID      ?? throw new ArgumentNullException(nameof(clientID));
			PKCEMode            = pkceMode;
			ClientSecret        = clientSecret  ?? (pkceMode!=PKCEMode.Required ? throw new ArgumentNullException(nameof(clientSecret)) : "");
			Scope               = scope;
			RedirectURI         = redirectURI   ?? throw new ArgumentNullException(nameof(redirectURI));
		}

#if !MVC5
		/// <summary>
		/// Create options from config
		/// </summary>
		/// <param name="cfg">Config section</param>
		/// <exception cref="ArgumentNullException"></exception>
		public Options(IConfigurationSection cfg)
		{
			ClientID            = cfg["ClientID"]		?? throw new ArgumentNullException(cfg.Path+":ClientID");
			PKCEMode            = GetPKCEMode(cfg);
			ClientSecret        = cfg["ClientSecret"]	?? (PKCEMode!=PKCEMode.Required ? throw new ArgumentNullException(cfg.Path+":ClientSecret") : "");
			Scope               = cfg["Scope"];
			RedirectURI         = cfg["RedirectURI"]	?? throw new ArgumentNullException(cfg.Path+":RedirectURI");
		}

		protected virtual PKCEMode GetPKCEMode(IConfigurationSection cfg)
		{
			return Enum.TryParse<PKCEMode>(cfg["PKCE"], false, out var mode) ? mode : PKCEMode.Optional;
		}
#endif

		/// <summary>
		/// For testing only
		/// </summary>
		/// <param name="clientID">Client ID for use in request</param>
		/// <param name="clientSecret">Client secret for use in service request</param>
		/// <param name="scope">Required service scope</param>
		/// <param name="redirectURI">Return from service URL after auth</param>
		/// <param name="testHandler">Handler for test requests</param>
		internal Options(string clientID, PKCEMode pkceMode, string clientSecret, string scope, string redirectURI, HttpMessageHandler testHandler)
			: this(clientID, pkceMode, clientSecret, scope, redirectURI)
		{
			TestHandler         = testHandler;
		}

		/// <summary>Client ID.</summary>
		public string ClientID			{ get; }

		/// <inheritdoc cref="Models.PKCEMode"/>
		public PKCEMode PKCEMode		{ get; }

		/// <summary>Client secret.</summary>
		public string ClientSecret		{ get; }

		/// <summary>Scope - contains set of permissions which user should give to your application.</summary>
		public string? Scope			{ get; }

		/// <summary>Redirect URI (URI user will be redirected to after authentication using third-party service).</summary>
		public string RedirectURI		{ get; }

		internal HttpMessageHandler? TestHandler		{ get; }
	}
}
