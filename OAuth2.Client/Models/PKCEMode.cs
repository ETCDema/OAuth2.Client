namespace OAuth2.Client.Models
{
	/// <summary>
	/// Режимы работы с PKCE
	/// </summary>
	public enum PKCEMode
	{
		/// <summary>Не используется - при запросах используется только <see cref="Options.ClientSecret"/></summary>
		NotUsed					= -1,

		/// <summary>Если в параметрах есть значение CodeVerifier, то включается PKCE, иначе используется <see cref="Options.ClientSecret"/></summary>
		Optional				= 0,

		/// <summary>В параметрах требуется заполнить CodeVerifier</summary>
		Required				= 1
	}
}
