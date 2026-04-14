using Transfer_MySQL_To_PGSQL;
using Transfer_MySQL_To_PGSQL.Interface;
using Transfer_MySQL_To_PGSQL.Service;


var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<Imysqlservice, mysqlservice>();
builder.Services.AddSingleton<Ipgsqlservice, pgservice>();
builder.Services.AddSingleton<IETLservice, ETLservice>();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
