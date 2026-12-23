namespace OAuth2.Client.Models
{
	/// <summary>
	/// Параметры для <see cref="IClient.GetLoginURI"></see> и <see cref="IClient.GetLoginURIAsync"></see>
	/// </summary>
#if NET4
	public struct GetLoginURIParam
	{
		/// <summary>Дополнительные данные, возвращаемые сервисом</summary>
		public string? State			{ get; set; }

		/// <summary>Подсказка для выбора аккаунта</summary>
		public string? Hint				{ get; set; }

		/// <summary>Куда перенаправлять пользователя со страницы OAuth2 сервиса</summary>
		public string? RedirectURI		{ get; set; }

		/// <summary>Код PKCE для режимов <see cref="PKCEMode.Optional"/> и <see cref="PKCEMode.Required"/></summary>
		public string? CodeVerifier		{ get; set; }
	}
#else
	public readonly ref struct GetLoginURIParam
	{
		/// <summary>Дополнительные данные, возвращаемые сервисом</summary>
		public string? State			{ get; init; }

		/// <summary>Подсказка для выбора аккаунта</summary>
		public string? Hint				{ get; init; }

		/// <summary>Куда перенаправлять пользователя со страницы OAuth2 сервиса</summary>
		public string? RedirectURI		{ get; init; }

		/// <summary>Код PKCE для режимов <see cref="PKCEMode.Optional"/> и <see cref="PKCEMode.Required"/></summary>
		public string? CodeVerifier		{ get; init; }
	}
#endif
}
