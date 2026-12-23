using System.Collections.Specialized;

#if !MVC5
using Microsoft.AspNetCore.Http;
#endif

namespace OAuth2.Client.Models
{
	/// <summary>
	/// Параметры для <see cref="IClient.GetUserInfo"></see> и <see cref="IClient.GetUserInfoAsync"></see>
	/// </summary>
	public readonly ref struct GetUserInfoParam
	{
		public GetUserInfoParam(NameValueCollection coll, string? redirectURI = null, string? codeVerifier = null)
		{
			Data				= new TokensData(coll);
			RedirectURI			= redirectURI;
			CodeVerifier		= codeVerifier;
		}

#if !MVC5
		public GetUserInfoParam(IQueryCollection coll, string? redirectURI = null, string? codeVerifier = null)
		{
			Data                = new TokensData(coll);
			RedirectURI         = redirectURI;
			CodeVerifier        = codeVerifier;
		}
#endif

		public TokensData Data			{ get; }

		/// <summary>Куда перенаправляли пользователя со страницы OAuth2 сервиса</summary>
		public string? RedirectURI		{ get; }

		/// <summary>Код PKCE для режимов <see cref="PKCEMode.Optional"/> и <see cref="PKCEMode.Required"/></summary>
		public string? CodeVerifier		{ get; }
	}
}
