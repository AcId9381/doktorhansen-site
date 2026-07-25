using DoktorHansen.WebInfra;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllers();

// Swagger/OpenAPI
builder.Services.AddSwaggerGen(c =>
{
    // Public doc
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "QuickStart API", Version = "v1" });

    // Dev-only diagnostics doc (only visible when running in Development)
    if (builder.Environment.IsDevelopment())
    {
        c.SwaggerDoc("Test", new OpenApiInfo { Title = "Diagnostics", Version = "dev" });
    }

    // Hide [DevelopmentOnly] endpoints outside Dev and route actions to docs by ApiExplorer group
    c.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(builder.Environment, defaultGroup: "v1");
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "QuickStart API v1");
        options.SwaggerEndpoint("/swagger/Test/swagger.json", "Diagnostics");
        options.RoutePrefix = "swagger";
    });
}

app.MapControllers();
app.Run();
