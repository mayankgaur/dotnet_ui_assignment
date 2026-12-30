using DocQueue.Api.Logging;
using DocQueue.Api.Services;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var fileLogging = builder.Configuration
    .GetSection(FileLoggingOptions.SectionName)
    .Get<FileLoggingOptions>() ?? new FileLoggingOptions();

builder.Logging.AddProvider(
    new RollingFileLoggerProvider(fileLogging, builder.Environment.ContentRootPath));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Document Capture API",
        Version = "v1",
        Description = "Bounded-concurrency document processing queue, batches, and user management API."
    });

   
});
builder.Services.AddSingleton<DocumentCaptureHub>();
builder.Services.AddSingleton<UserStore>();
builder.Services.AddSingleton<BatchStore>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<DocumentCaptureHub>());
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Document Capture API v1");
        options.RoutePrefix = "swagger";
    });
}
app.UseCors();
app.MapControllers();

app.Run();
