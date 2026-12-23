#if MVC5
using System.Collections.Specialized;
using System.Threading;
using System.Threading.Tasks;
#else
using Microsoft.AspNetCore.Http;
#endif

using OAuth2.Client.Models;

namespace OAuth2
{
	/// <summary>
	/// API клиента OAuth2 сервиса
	/// </summary>
	public interface IClient
	{
		/// <summary>Название сервиса</summary>
		string Name				{ get; }

		/// <inheritdoc cref="Models.PKCEMode"/>
		PKCEMode PKCEMode		{ get; }

		/// <summary>
		/// Получить URI на страницу авторизации сервиса асинхронно
		/// </summary>
		/// <param name="state">Дополнительные данные, возвращаемые сервисом</param>
		/// <param name="cancellationToken"></param>
		/// <returns>URI на страницу авторизации сервиса</returns>
		Task<string> GetLoginURIAsync(GetLoginURIParam param, CancellationToken cancellationToken = default);

		/// <summary>
		/// Получить URI на страницу авторизации сервиса синхронно
		/// </summary>
		/// <param name="state">Дополнительные данные, возвращаемые сервисом</param>
		/// <returns>URI на страницу авторизации сервиса</returns>
		string GetLoginURI(GetLoginURIParam param);

		/// <summary>
		/// Получить информацию о пользователе по данным, полученными со страницы сервиса авторизации асинхронно.
		/// Обычно передается code, но могут быть варианты, поэтому требуются все параметры запроса.
		/// </summary>
		/// <param name="param">Параметры запроса</param>
		/// <param name="cancellationToken"></param>
		/// <returns>Информация о пользователе, выполнившем вход через сервис авторизации.</returns>
		Task<IUserInfo> GetUserInfoAsync(GetUserInfoParam param, CancellationToken cancellationToken = default);

		/// <summary>
		/// Получить информацию о пользователе по данным, полученными со страницы сервиса авторизации синхронно.
		/// Обычно передается code, но могут быть варианты, поэтому требуются все параметры запроса.
		/// </summary>
		/// <param name="param">Параметры запроса</param>
		/// <returns>Информация о пользователе, выполнившем вход через сервис авторизации.</returns>
		IUserInfo GetUserInfo(GetUserInfoParam param);

		/// <summary>
		/// Генерирует code_verifier (43 символа) — 32 случайных байта в base64url.
		/// </summary>
		/// <param name="byteLength">Длинна кода, допустимы значения от 32 до 96</param>
		string NewCodeVerifier(int byteLength = 32);
	}
}
