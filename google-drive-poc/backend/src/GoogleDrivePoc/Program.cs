using GoogleDrivePoc;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicy = "frontend";

builder.Services.Configure<GoogleOAuthOptions>(
    builder.Configuration.GetSection(GoogleOAuthOptions.SectionName));
builder.Services.AddSingleton<GoogleConnectorService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options => options.AddPolicy(CorsPolicy, policy =>
    policy.WithOrigins(builder.Configuration[$"{GoogleOAuthOptions.SectionName}:FrontendUrl"] ?? "http://localhost:4200")
          .AllowAnyHeader()
          .AllowAnyMethod()
          .WithExposedHeaders("Content-Disposition")));

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors(CorsPolicy);

AuthEndpoints.Map(app);        // Google OAuth — consent / token lifecycle
DriveFilesEndpoints.Map(app);  // Google Drive — list / download / export

app.Run();
