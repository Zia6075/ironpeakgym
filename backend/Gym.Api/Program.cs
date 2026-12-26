// IRON PEAK GYM API - standalone run (dotnet run)
// The desktop EXE calls ApiBootstrap.Build() directly
var app = Gym.Api.ApiBootstrap.Build(args);
app.Run();
