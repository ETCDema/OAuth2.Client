using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;

#if MVC5
using System;
using System.Collections.Specialized;
using System.Threading.Tasks;
using System.Threading;
#else
using Microsoft.AspNetCore.Http;
#endif

using OAuth2.Client.Models;

using RestSharp;
using RestSharp.Authenticators.OAuth2;

namespace OAuth2.Client
{
	/// <summary>
	/// For OAuth2 based clients
	/// </summary>
	/// <typeparam name="TUserInfo">Тип модели пользоввателя</typeparam>
	public abstract class OAuth2Based<TUserInfo> : IClient
		where TUserInfo : IUserInfo
	{
		protected static readonly string ACCESSTOKENKEY	= "access_token";
		protected static readonly string REFRESHTOKENKEY= "refresh_token";
		protected static readonly string EXPIRESKEY		= "expires_in";
		protected static readonly string TOKENTYPEKEY	= "token_type";
		protected static readonly string USERAGENT      = "RestSharp/107";

		/// <summary>Настройки клиента</summary>
		protected internal readonly Options Options;

		/// <summary>Транспортный клиент для получения кода</summary>
		protected readonly RestClient AccessCodeClient;

		/// <summary>Транспортный клиент для получения токена доступа</summary>
		protected readonly RestClient AccessTokenClient;

		/// <summary>Транспортный клиент для получения данных пользователя</summary>
		protected readonly RestClient UserInfoClient;

		private readonly byte[] _codeBase;

		/// <summary>
		/// Конструктор
		/// </summary>
		/// <param name="opt"></param>
		public OAuth2Based(Options opt)
		{
			Options             = opt;

			AccessCodeClient	= NewAccessCodeClient();
			AccessTokenClient   = NewAccessTokenClient();
			UserInfoClient		= NewUserInfoClient();

			_codeBase           = Encoding.ASCII.GetBytes($"[{opt.ClientID}]{opt.ClientSecret}");
		}

		/// <inheritdoc/>
		public abstract string Name		{ get; }

		/// <inheritdoc/>
		public PKCEMode PKCEMode		{ get { return Options.PKCEMode; } }

		/// <summary>
		/// Создать транспортный клиент для получения кода
		/// </summary>
		/// <returns></returns>
		protected abstract RestClient NewAccessCodeClient();

		/// <summary>
		/// Создать транспортный клиент для получения токена доступа
		/// </summary>
		/// <returns></returns>
		protected abstract RestClient NewAccessTokenClient();

		/// <summary>
		/// Создать транспортный клиент для получения данных пользователя
		/// </summary>
		/// <returns></returns>
		protected abstract RestClient NewUserInfoClient();

		/// <summary>
		/// Создать экземпляр настроек RestClient с указанным baseUrl
		/// </summary>
		/// <param name="baseUrl"></param>
		/// <returns></returns>
		/// <exception cref="ArgumentNullException"></exception>
		protected virtual RestClientOptions NewOptions(string baseUrl)
		{
			if (string.IsNullOrEmpty(baseUrl)) throw new ArgumentNullException(nameof(baseUrl));

			return new RestClientOptions
			{
				UserAgent				= USERAGENT,
				BaseUrl					= new Uri(baseUrl),
				ConfigureMessageHandler	= Options.TestHandler!=null
										? h => Options.TestHandler
										: null
			};
		}

		/// <inheritdoc/>
		public virtual Task<string> GetLoginURIAsync(GetLoginURIParam param, CancellationToken cancellationToken = default)
		{
			return Task.FromResult(GetLoginURI(param));
		}

		/// <inheritdoc/>
		public virtual string GetLoginURI(GetLoginURIParam param)
		{
			var req             = new RestRequest()
									.AddParameter("response_type",  "code")
									.AddParameter("client_id",      Options.ClientID)
									.AddParameter("redirect_uri",   string.IsNullOrEmpty(param.RedirectURI) ? Options.RedirectURI : param.RedirectURI);

			if (!String.IsNullOrEmpty(Options.Scope))
				req.AddParameter("scope", Options.Scope);

			if (!String.IsNullOrEmpty(param.State))
				req.AddParameter("state", param.State);

			if (PKCEMode==PKCEMode.Optional && !string.IsNullOrEmpty(param.CodeVerifier) || PKCEMode==PKCEMode.Required)
			{
				if (string.IsNullOrEmpty(param.CodeVerifier)) throw new ArgumentNullException(nameof(param.CodeVerifier));
				
				var codeVerifierArr		= Encoding.ASCII.GetBytes(param.CodeVerifier);

				using var hash			= SHA256.Create();
				var codeChallenge		= hash.ComputeHash(codeVerifierArr);
				var codeChallengeB64	= Base64URL.Encode(codeChallenge);

				req.AddParameter("code_challenge", codeChallengeB64)
				   .AddParameter("code_challenge_method", "S256");
			}

			InitLoginURIRequest(req, param);

			return AccessCodeClient.BuildUri(req).ToString();
		}

		/// <summary>
		/// Инициализировать запрос для входа на страницу авторизации сервиса
		/// </summary>
		/// <param name="request">Запрос для инициализации</param>
		protected abstract void InitLoginURIRequest(RestRequest request, GetLoginURIParam param);

		/// <summary>
		/// Получить информацию о пользователе по данным, полученными со страницы сервиса авторизации.
		/// Обычно передается code, но могут быть варианты, поэтому требуются все параметры запроса.
		/// </summary>
		/// <param name="parameters">Параметры запроса</param>
		/// <param name="cancellationToken"></param>
		/// <returns>Информация о пользователе, выполнившем вход через сервис авторизации.</returns>
		public Task<TUserInfo> GetUserInfoAsync(GetUserInfoParam param, CancellationToken cancellationToken = default)
		{
			// Контекст для получения данных
			var ctx 			= CheckErrorAndSetState(new Ctx	// Проверяем, если ошибки и забираем переданное в GetLoginURIAsync значение state
			{
				GrantType       = "authorization_code",
				RedirectURI		= param.RedirectURI,
				CodeVerifier	= param.CodeVerifier,
				Params          = param.Data
			});

			return GetUserInfoAsync(ctx, cancellationToken);
		}

		/// <summary>
		/// Получить строку-подсказку для следующего входа
		/// </summary>
		/// <param name="info">Информация о пользователе, на основе которой формируется подсказка</param>
		/// <returns></returns>
		public virtual string? GetHint(IUserInfo info)
		{
			return null;
		}

		/// <inheritdoc/>
		public virtual string NewCodeVerifier(int byteLength = 32)
		{
			if (byteLength < 32 || byteLength > 96)
				throw new ArgumentOutOfRangeException(nameof(byteLength), "Длина должна быть от 32 до 96 байт (даёт 43–128 символов base64url).");

			var bytes           = new byte[byteLength];
#if NET5_0_OR_GREATER
			RandomNumberGenerator.Fill(bytes);
#else
			using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
#endif
			return Base64URL.Encode(bytes);
		}

		/// <summary>
		/// Получить информацию о пользователе по данным, полученными со страницы сервиса авторизации.
		/// Обычно передается code, но могут быть варианты, поэтому требуются все параметры запроса.
		/// 
		/// Работает аналогично <see cref="GetUserInfoAsync(GetUserInfoParam, CancellationToken)"/>
		/// Основное отличие - отслеживание запроса/ответа, для использования в тестах.
		/// </summary>
		/// <param name="parameters">Параметры запроса</param>
		/// <param name="onReq">Обработчик запроса/ответа (Request.URL, Request.Headers+Request.Body, Response.Content)</param>
		/// <param name="cancellationToken"></param>
		/// <returns>Информация о пользователе, выполнившем вход через сервис авторизации.</returns>
		internal virtual Task<TUserInfo> GetUserInfoAsync(GetUserInfoParam param, Action<string, string?, string?> onReq, CancellationToken cancellationToken = default)
		{
			// Контекст для получения данных
			var ctx 			= CheckErrorAndSetState(new _dumpCtx(onReq)	// Проверяем, если ошибки и забираем переданное в GetLoginURIAsync значение state
			{
				GrantType       = "authorization_code",
				RedirectURI     = param.RedirectURI,
				CodeVerifier    = param.CodeVerifier,
				Params          = param.Data
			});

			return GetUserInfoAsync(ctx, cancellationToken);
		}

		/// <summary>
		/// Реализация получения информации о пользователе по данным, полученными со страницы сервиса авторизации.
		/// Обычно передается code, но могут быть варианты, поэтому требуются все параметры запроса и доступны они через ctx.Params.
		/// </summary>
		/// <param name="ctx">Контекст</param>
		/// <param name="cancellationToken"></param>
		/// <returns>Информация о пользователе, выполнившем вход через сервис авторизации.</returns>
		protected virtual async Task<TUserInfo> GetUserInfoAsync(Ctx ctx, CancellationToken cancellationToken)
		{
			// Запрос токена доступа, проверка
			await _queryAccessTokenAsync(ctx, cancellationToken).ConfigureAwait(false);

			// Запрос информации о пользователе
			ctx.Client          = UserInfoClient;
			ctx.Request         = new RestRequest();
			ctx.Request.AddHeader("Accept", "application/json");
			ctx.Response		= null;
			ctx.Content         = null;
			ctx.RawContent		= null;
			await QueryUserInfoAsync(ctx, cancellationToken).ConfigureAwait(false);

			// Раскладка данных в модель
			var result          = ParseUserInfo(ctx);
			result.ProviderName = Name;

			return result;
		}

		/// <summary>
		/// Запрос токена доступа к информации пользователя.
		/// В случае успешного запроса будут заполнены свойства AccessToken, RefreshToken, TokenType, ExpiresAt
		/// </summary>
		/// <param name="ctx">Контекст</param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="Exception"></exception>
		protected virtual async Task QueryAccessTokenAsync(Ctx ctx, CancellationToken cancellationToken = default)
		{
			await ExecuteAndVerifyAsync(ctx, false, cancellationToken).ConfigureAwait(false);

			var content         = ctx.Content ?? throw new Exception("ctx.Content==null");

			ctx.TokenType       = content.TryGet(TOKENTYPEKEY);
			ctx.AccessToken     = content.TryGet(ACCESSTOKENKEY);
			if (String.IsNullOrEmpty(ctx.AccessToken)) throw new Exception(ACCESSTOKENKEY+"==null");

			if (ctx.GrantType != "refresh_token")
				ctx.RefreshToken= content.TryGet(REFRESHTOKENKEY);

			if (Int32.TryParse(content.TryGet(EXPIRESKEY), out int expiresIn))
				ctx.ExpiresAt   = DateTime.Now.AddSeconds(expiresIn);
		}

		protected virtual async Task AddAccessTokenAsync(Ctx ctx, CancellationToken cancellationToken = default)
		{
			if ("bearer".Equals(ctx.TokenType, StringComparison.OrdinalIgnoreCase))
				ctx.Request.AddHeader("Authorization", "Bearer " + ctx.AccessToken);
			else
				await new OAuth2UriQueryParameterAuthenticator(ctx.AccessToken!).Authenticate(ctx.Client, ctx.Request).ConfigureAwait(false);
		}

		/// <summary>
		/// Запрос информации о пользователе с использованием AccessToken
		/// </summary>
		/// <param name="ctx">Контекст</param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		protected virtual async Task QueryUserInfoAsync(Ctx ctx, CancellationToken cancellationToken = default)
		{
			await AddAccessTokenAsync(ctx, cancellationToken).ConfigureAwait(false);
			await ExecuteAndVerifyAsync(ctx, false, cancellationToken).ConfigureAwait(false);
		}

		/// <summary>
		/// Раскладка полученных данных в модель, обычно данные берутся из ctx.Content
		/// </summary>
		/// <param name="ctx">Контекст</param>
		/// <returns>Заполненная модель информации о пользователе</returns>
		protected abstract TUserInfo ParseUserInfo(Ctx ctx);

		/// <summary>
		/// Проверить пришедшие данные на наличие ошибки и вернуть значение state, переданное в GetLoginURIAsync
		/// </summary>
		/// <param name="data"></param>
		/// <returns></returns>
		/// <exception cref="Exception"></exception>
		protected virtual Ctx CheckErrorAndSetState(Ctx ctx)
		{
			switch (PKCEMode)
			{
				case PKCEMode.NotUsed:
				case PKCEMode.Optional:
					break;

				case PKCEMode.Required:
					if (string.IsNullOrEmpty(ctx.CodeVerifier)) throw new ArgumentNullException(nameof(ctx.CodeVerifier));
					break;

				default:
					throw new NotSupportedException($"Not supported PKCEMode = {PKCEMode}");
			}

			var data            = ctx.Params;
			var error			= data.TryGet("error");
			if (!string.IsNullOrEmpty(error)) throw new Exception(error);
			ctx.State			= data.TryGet("state");
			return ctx;
		}

		/// <summary>
		/// Начальная инициализация запроса AccessToken и запуск его получения
		/// </summary>
		/// <param name="ctx"></param>
		/// <param name="parameters"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		private async Task _queryAccessTokenAsync(Ctx ctx, CancellationToken cancellationToken = default)
		{
			if (ctx.Params==null) throw new NullReferenceException("ctx.Params==null");

			ctx.Client			= AccessTokenClient;
			var request			= ctx.Request = new RestRequest();
			request.Method		= Method.Post;
			request.AddHeader("Accept", "application/json");
			request.AddParameter("grant_type",		ctx.GrantType)
					.AddParameter("client_id",		Options.ClientID);

			switch (PKCEMode)
			{
				case PKCEMode.NotUsed:
					request.AddParameter("client_secret", Options.ClientSecret);
					break;

				case PKCEMode.Optional:
					if (string.IsNullOrEmpty(ctx.CodeVerifier))
						request.AddParameter("client_secret", Options.ClientSecret);
					else
						ctx.Request.AddParameter("code_verifier", ctx.CodeVerifier);
					break;

				case PKCEMode.Required:
					ctx.Request.AddParameter("code_verifier", ctx.CodeVerifier);
					break;

				default:
					throw new NotSupportedException($"Not supported PKCEMode = {PKCEMode}");
			}

			if (ctx.GrantType == "refresh_token")
				request	.AddParameter("refresh_token",	ctx.Params.Get("refresh_token"));
			else
				request	.AddParameter("code",			ctx.Params.Get("code"))
						.AddParameter("redirect_uri",	string.IsNullOrEmpty(ctx.RedirectURI) ? Options.RedirectURI : ctx.RedirectURI);

			await QueryAccessTokenAsync(ctx, cancellationToken).ConfigureAwait(false);
		}

		/// <summary>
		/// Выполнить запрос ctx.Request, проверить на наличие результата и заполнить ctx.Response, ctx.RawContent и ctx.Content
		/// </summary>
		/// <param name="ctx"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="Exception"></exception>
		protected virtual async Task ExecuteAndVerifyAsync(Ctx ctx, bool mayEmpty, CancellationToken cancellationToken = default)
		{
			var response        = await ctx.Client.ExecuteAsync(ctx.Request, cancellationToken).ConfigureAwait(false);
			if (response.ErrorException!=null)
				throw response.ErrorException;

			if (!mayEmpty && (response.RawBytes==null || response.RawBytes.Length==0) || (response.StatusCode != HttpStatusCode.OK && response.StatusCode != HttpStatusCode.Created))
				throw new Exception("Invalid response: "+response.StatusCode+" -> "+response.Content);

			ctx.Response        = response;
			if (IsTextContent(response.ContentType))
			{
				ctx.RawContent  = response.Content;
				ctx.Content     = ParseTokenResponse(ctx.RawContent);

				if (ctx.Content!=null)
				{
					var err     = ctx.Content.TryGet("error_description") ??
								  ctx.Content.TryGet("error") ?? 
								  ctx.Content.TryGet("error.error_msg");
					if (!string.IsNullOrEmpty(err)) throw new Exception(err);
				}
			} else if (response.RawBytes!=null)
			{
				var encoded     = Convert.ToBase64String(response.RawBytes);
				var ct          = response.ContentType;

				if (ct=="image/jpeg" || ct=="image/png")
					encoded		= "data:"+ct+";base64,"+encoded;

				ctx.RawContent  = encoded;
				ctx.Content     = null;
			} else
			{
				ctx.RawContent  = null;
				ctx.Content     = null;
			}
		}

		protected virtual bool IsTextContent(string? ct)
		{
			return ct!=null && (ct.StartsWith("text/") || ct.EndsWith("/json"));
		}

		/// <summary>
		/// Разобрать данные из строки в объект
		/// </summary>
		/// <param name="content">Данные в строке, может быть как JSON так и FormData</param>
		/// <returns></returns>
		protected virtual TokensData? ParseTokenResponse(string? content)
		{
			if (String.IsNullOrEmpty(content)) return null;

			try
			{
				// response can be sent in JSON format
				return new TokensData(JsonDocument.Parse(content!).RootElement);
			} catch (JsonException)
			{
				// or it can be in "query string" format (param1=val1&param2=val2)
				return new TokensData(HttpUtility.ParseQueryString(content));
			}
		}

		/// <summary>
		/// Генерация кода проверки запросов на основе ClientSecret и state.
		/// Менее безопасно, чем генерация случайных данных для каждого запроса, но нужна для совместимости со старым кодом.
		/// </summary>
		/// <param name="state">Дополнительные данные для генерации кода</param>
		/// <returns></returns>
		/// <exception cref="Exception"></exception>
		protected internal virtual string BuildCodeVerifier(string state)
		{
			if (string.IsNullOrWhiteSpace(state)) throw new Exception("Required state value");

			var stateBytes      = Encoding.UTF8.GetBytes(state);
			var stateSize       = stateBytes.Length;
			var codeSize        = _codeBase.Length;
			var codeVerifier    = new byte[codeSize];

			if (codeSize<=stateSize)
			{
				for (int i = 0; i < codeSize; i++)
				{
					codeVerifier[i]     = (byte)(_codeBase[i] ^ stateBytes[i]);
				}
			} else
			{
				for (int i = 0; i < codeSize; i++)
				{
					codeVerifier[i]     = (byte)(_codeBase[i] ^ stateBytes[i % stateSize]);
				}
			}

			return Base64URL.Encode(codeVerifier);
		}

		/// <summary>Контекст запроса данных</summary>
		protected class Ctx
		{
#pragma warning disable CS8618 // Поле, не допускающее значения NULL, должно содержать значение, отличное от NULL, при выходе из конструктора. Возможно, стоит объявить поле как допускающее значения NULL.

			/// <summary>Клиент для выполнения запроса</summary>
			public RestClient Client;

			/// <summary>Запрос</summary>
			public virtual RestRequest Request			{ get; set; }

			/// <summary>Параметры для callback</summary>
			public TokensData Params;

#pragma warning restore CS8618 // Поле, не допускающее значения NULL, должно содержать значение, отличное от NULL, при выходе из конструктора. Возможно, стоит объявить поле как допускающее значения NULL.

			/// <summary>Ответ</summary>
			public virtual RestResponse? Response		{ get; set; }

			/// <summary>Если передавали RedirectURI в <see cref="GetLoginURIAsync"/> или в <see cref="GetLoginURI"/>, то при получении AccessToken нужно передавать его же</summary>
			public string? RedirectURI					{ get; internal set; }

			/// <summary>Код PKCE для режимов <see cref="PKCEMode.Optional"/> и <see cref="PKCEMode.Required"/></summary>
			public string? CodeVerifier					{ get; init; }

			/// <summary>Необработанный ответ</summary>
			public string? RawContent;

			/// <summary>Ответ, разложенный в структуру</summary>
			public TokensData? Content;

			/// <summary>Тип доступа</summary>
			public string? GrantType;

			/// <summary>Токен доступа</summary>
			public string? AccessToken;

			/// <summary>Токен для обновления токена доступа</summary>
			public string? RefreshToken;

			/// <summary>Тип токена</summary>
			public string? TokenType;

			/// <summary>Срок жизни токена</summary>
			public DateTime? ExpiresAt;

			/// <summary>Значение, переданное в GetLoginURIAsync</summary>
			public string? State;
		}

		/// <summary>
		/// Контекст запроса данных с дампом запросов
		/// </summary>
		private class _dumpCtx : Ctx
		{
			private readonly Action<string, string?, string?> _onReq;

			public _dumpCtx(Action<string, string?, string?> onReq)
				: base()
			{
				_onReq			= onReq;
			}

			public override RestRequest Request
			{
				get => base.Request;
				set
				{
					base.Request= value;
					value.OnBeforeRequest = req =>
					{
						var reqTxt		= "Headers: [ "+req.Headers.ToString()+"User-Agent: "+USERAGENT+"\n ]";
						if (req.Content!=null)
							reqTxt		+= ", Body: "+req.Content.ReadAsStringAsync().Result;

						_onReq(">>>", string.Concat("[", req.Method, "]", req.RequestUri), reqTxt);

						return new ValueTask(Task.CompletedTask);
					};
				}
			}

			public override RestResponse? Response
			{
				get => base.Response;
				set
				{
					base.Response		= value;
					if (value!=null)
					{
						var contentType	= value.ContentType;
						var content     = OAuth2Based<TUserInfo>._dumpCtx._toString(contentType, value.RawBytes);

						_onReq("<<<", contentType, content);
					}
				}
			}

			private static string? _toString(string? contentType, byte[]? raw)
			{
				if (raw==null || raw.Length==0) return null;

				if (contentType!=null && contentType.ToLower().Contains("application/json"))
					return Encoding.UTF8.GetString(raw);
				else
					return Convert.ToBase64String(raw);
			}
		}

		/// <inheritdoc/>
		Task<IUserInfo> IClient.GetUserInfoAsync(GetUserInfoParam param, CancellationToken cancellationToken)
		{
			var originalTask	= GetUserInfoAsync(param, cancellationToken);
			var tcs				= new TaskCompletionSource<IUserInfo>(TaskCreationOptions.RunContinuationsAsynchronously);

			originalTask.ContinueWith(t =>
			{
				if (t.IsCanceled) tcs.TrySetCanceled(cancellationToken);
				else if (t.IsFaulted) tcs.TrySetException(t.Exception!.InnerExceptions);
				else tcs.TrySetResult(t.Result); // TUserInfo -> IUserInfo неявно
			}, TaskContinuationOptions.ExecuteSynchronously);

			return tcs.Task;
		}

		/// <inheritdoc/>
		IUserInfo IClient.GetUserInfo(GetUserInfoParam param)
		{
			using var token     = new CancellationTokenSource();
			token.CancelAfter(TimeSpan.FromSeconds(15));
			return GetUserInfoAsync(param, token.Token).Result;
		}
	}
}
