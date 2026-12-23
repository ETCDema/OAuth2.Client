#if MVC5
using System.Collections.Specialized;
using System.Threading;
using System.Threading.Tasks;
#else
using Microsoft.AspNetCore.Http;
#endif

using OAuth2.Client.Models;

namespace OAuth2.Client
{
	/// <summary>
	/// Для совместимости со старым кодом
	/// </summary>
	public static class IClientObsoleteMethods
	{
		/// <summary>
		/// Получить URI на страницу авторизации сервиса асинхронно
		/// </summary>
		/// <param name="state">Дополнительные данные, возвращаемые сервисом</param>
		/// <param name="cancellationToken"></param>
		/// <returns>URI на страницу авторизации сервиса</returns>
		public static Task<string> GetLoginURIAsync(this IClient client, string? state = null, string? hint = null, string? redirectURI = null, CancellationToken cancellationToken = default)
		{
			return client.GetLoginURIAsync(new() { State = state, Hint = hint, RedirectURI = redirectURI }, cancellationToken);
		}

		/// <summary>
		/// Получить URI на страницу авторизации сервиса синхронно
		/// </summary>
		/// <param name="state">Дополнительные данные, возвращаемые сервисом</param>
		/// <returns>URI на страницу авторизации сервиса</returns>
		public static string GetLoginURI(this IClient client, string? state = null, string? hint = null, string? redirectURI = null)
		{
			return client.GetLoginURI(new () { State = state, Hint = hint, RedirectURI = redirectURI });
		}

		/// <summary>
		/// Получить информацию о пользователе по данным, полученными со страницы сервиса авторизации асинхронно.
		/// Обычно передается code, но могут быть варианты, поэтому требуются все параметры запроса.
		/// </summary>
		/// <param name="parameters">Параметры запроса</param>
		/// <param name="cancellationToken"></param>
		/// <returns>Информация о пользователе, выполнившем вход через сервис авторизации.</returns>
#if MVC5
		public static Task<IUserInfo> GetUserInfoAsync(this IClient client, NameValueCollection parameters, string? redirectURI = null, CancellationToken cancellationToken = default)
#else
		public static Task<IUserInfo> GetUserInfoAsync(this IClient client, IQueryCollection parameters, string? redirectURI = null, CancellationToken cancellationToken = default)
#endif
		{
			return client.GetUserInfoAsync(new (parameters, redirectURI), cancellationToken);
		}

		/// <summary>
		/// Получить информацию о пользователе по данным, полученными со страницы сервиса авторизации синхронно.
		/// Обычно передается code, но могут быть варианты, поэтому требуются все параметры запроса.
		/// </summary>
		/// <param name="parameters">Параметры запроса</param>
		/// <returns>Информация о пользователе, выполнившем вход через сервис авторизации.</returns>
#if MVC5
		public static IUserInfo GetUserInfo(this IClient client, NameValueCollection parameters, string? redirectURI = null)
#else
		public static IUserInfo GetUserInfo(this IClient client, IQueryCollection parameters, string? redirectURI = null)
#endif
		{
			return client.GetUserInfo(new (parameters, redirectURI));
		}
	}
}
