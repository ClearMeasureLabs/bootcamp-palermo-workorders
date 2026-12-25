var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddConnectionString("SqlConnectionString");

builder.AddDotnetProject("ui-server", "../UI/Server/UI.Server.csproj")
    .WithReference(sql);

builder.AddDotnetProject("worker", "../Worker/Worker.csproj")
    .WithReference(sql);

builder.Build().Run();