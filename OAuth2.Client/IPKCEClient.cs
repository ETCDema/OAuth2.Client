#if MVC5
using System.Collections.Specialized;
using System.Threading.Tasks;
using System.Threading;
#else
using Microsoft.AspNetCore.Http;
#endif

using OAuth2.Client.Models;

namespace OAuth2.Client
{
	public interface IPKCEClient
	{
		/// <summary>
		/// Генерирует code_verifier (43 символа) — 32 случайных байта в base64url.
		/// </summary>
		/// <param name="byteLength">Длинна кода, допустимы значения от 32 до 96</param>
		string NewCodeVerifier(int byteLength = 32);

		/// <inheritdoc cref="IClient.GetLoginURIAsync"/>
		/// <param name="codeVerifier">Код для проверки запросов</param>
		Task<string> GetLoginURIAsync(string codeVerifier, string? state = null, string? hint = null, string? redirectURI = null, CancellationToken cancellationToken = default);

		/// <inheritdoc cref="IClient.GetLoginURI"/>
		/// <param name="codeVerifier">Код для проверки запросов</param>
		string GetLoginURI(string codeVerifier, string? state = null, string? hint = null, string? redirectURI = null);

#if MVC5
		/// <inheritdoc cref="IClient.GetUserInfoAsync"/>
		/// <param name="codeVerifier">Код для проверки запросов</param>
		Task<IUserInfo> GetUserInfoAsync(string codeVerifier, NameValueCollection parameters, CancellationToken cancellationToken = default);
#else
		/// <inheritdoc cref="IClient.GetUserInfoAsync"/>
		/// <param name="codeVerifier">Код для проверки запросов</param>
		Task<IUserInfo> GetUserInfoAsync(string codeVerifier, IQueryCollection parameters, CancellationToken cancellationToken = default);
#endif

#if MVC5
		/// <inheritdoc cref="IClient.GetUserInfo"/>
		/// <param name="codeVerifier">Код для проверки запросов</param>
		IUserInfo GetUserInfo(string codeVerifier, NameValueCollection parameters);
#else
		/// <inheritdoc cref="IClient.GetUserInfo"/>
		/// <param name="codeVerifier">Код для проверки запросов</param>
		IUserInfo GetUserInfo(string codeVerifier, IQueryCollection parameters);
#endif

	}
}
