using OAuth2;
using OAuth2.Client.Models;

using Microsoft.AspNetCore.Routing;

var env                         = _getArgValue(args, HostDefaults.EnvironmentKey)
								?? Environment.GetEnvironmentVariable("ASPNETCORE_"+WebHostDefaults.EnvironmentKey.ToUpper())
								?? "Production";

Console.WriteLine("Use environment="+env);

var cfg							= new ConfigurationBuilder()
									.SetBasePath(Directory.GetCurrentDirectory())
									.AddJsonFile("appsettings.json",				optional: true, reloadOnChange: false)	// Общая часть настроек
									.AddJsonFile("appsettings.secret.json",			optional: true, reloadOnChange: false)  // Общая часть настроек с паролями, ключами и т.п., что нельзя распространять
									.AddJsonFile($"appsettings.{env}.json",			optional: true, reloadOnChange: false)	// Настройки для текущего окружения: разработка, боевое и т.п.
									.AddJsonFile($"appsettings.{env}.secret.json",	optional: true, reloadOnChange: false)
									.Build();

#if NET4
using var host                  = new WebHostBuilder()
									.ConfigureAppConfiguration(cfgBuilder =>
									{
										cfgBuilder.Sources.Clear();                     // Сносим то, что создано автоматом. TODO: возможно стоит как-то иначе собирать host?
										cfgBuilder.AddConfiguration(cfg);               // Добавляем ранее созданную конфигурацию
									})
									.UseSetting("hostBuilder:reloadConfigOnChange", "false")
									.UseSetting(WebHostDefaults.PreventHostingStartupKey, "true")
									.UseKestrel(opt =>
									{
										opt.Configure(cfg.GetSection("Kestrel"));
									})
									.ConfigureServices((ctx, services) =>
									{
										var clientsCfg          = ctx.Configuration.GetSection("OAuth2Clients");
										foreach (var clientCfg in clientsCfg.GetChildren())
										{
											var ctName          = clientCfg.Key;
											var ctype           = Type.GetType(ctName, true)!;

											var optionsType     = clientCfg["OptionsType"];
											var otype           = default(Type);
											if (string.IsNullOrEmpty(optionsType))
											{
												var opt         = new Options(clientCfg);
												var client      = (IClient)Activator.CreateInstance(ctype, opt)!;
												services.AddSingleton(client);
											} else
											{
												otype           = Type.GetType(optionsType, true)!;
												var opt         = Activator.CreateInstance(otype, clientCfg);
												var client      = (IClient)Activator.CreateInstance(ctype, opt)!;
												services.AddSingleton(client);
											}
										}

										services.AddMvc();
									})
									.Configure(appBuilder =>
									{
										var env = appBuilder.ApplicationServices.GetRequiredService<Microsoft.AspNetCore.Hosting.IHostingEnvironment>();
										if (env.IsDevelopment())
											appBuilder.UseDeveloperExceptionPage();

										appBuilder
												.UseStaticFiles()
												.UseMvc();				// ASP.NET Core 2.2: UseEndpointRouting()/UseEndpoint() появились только в 3.0
									})
									.Build();
#else
using var host					= Host.CreateDefaultBuilder(args)
									.ConfigureAppConfiguration(cfgBuilder =>
									{
										cfgBuilder.Sources.Clear();						// Сносим то, что создано автоматом. TODO: возможно стоит как-то иначе собирать host?
										cfgBuilder.AddConfiguration(cfg);				// Добавляем ранее созданную конфигурацию
									})
									.ConfigureWebHostDefaults(webBuilder =>
									{
										// Регистрация MVC должна происходить в web-хосте: AddMvc()/AddControllers()
										// обнаруживают контроллеры и Razor-представления текущей сборки только если на
										// момент вызова уже зарегистрирован IWebHostEnvironment (ApplicationName).
										// В generic-хосте ConfigureServices выполняется раньше регистрации окружения,
										// поэтому сборка приложения не попадала в ApplicationPartManager и все
										// маршруты возвращали 404.
										webBuilder
											.ConfigureServices((ctx, services) =>
											{
												var clientsCfg          = ctx.Configuration.GetSection("OAuth2Clients");
												foreach (var clientCfg in clientsCfg.GetChildren())
												{
													var ctName          = clientCfg.Key;
													var ctype           = Type.GetType(ctName, true)!;

													var optionsType     = clientCfg["OptionsType"];
													var otype           = default(Type);
													if (string.IsNullOrEmpty(optionsType))
													{
														var opt         = new Options(clientCfg);
														var client      = (IClient)Activator.CreateInstance(ctype, opt)!;
														services.AddSingleton(client);
													} else
													{
														otype           = Type.GetType(optionsType, true)!;
														var opt         = Activator.CreateInstance(otype, clientCfg);
														var client      = (IClient)Activator.CreateInstance(ctype, opt)!;
														services.AddSingleton(client);
													}
												}
												services.AddMvc();
											})
											.Configure(appBuilder =>
											{
												var env             = appBuilder.ApplicationServices.GetRequiredService<IWebHostEnvironment>();
												if (env.IsDevelopment())
													appBuilder.UseDeveloperExceptionPage();

												appBuilder
														.UseStaticFiles()
														.UseRouting()
														.UseEndpoints(endpoints =>
														{
															endpoints.MapControllers();
														});
											});
									})
									.Build();                                           // Подготовка
#endif

host.Run();

static string? _getArgValue(string[] args, string name)
{
	if (args!=null && args.Length>0)
	{
		name					= "--"+name+"=";
		foreach (string arg in args)
		{
			if (arg.StartsWith(name))
#pragma warning disable IDE0057 // Использовать оператор диапазона
				return arg.Substring(name.Length);
#pragma warning restore IDE0057 // Использовать оператор диапазона
		}
	}

	return null;
}
