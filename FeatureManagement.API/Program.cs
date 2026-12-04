using Microsoft.FeatureManagement;
using Scalar.AspNetCore;
using Silinecek.Filters;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors();

builder.Services.AddHttpContextAccessor(); // Filtre içinde HttpContext kullanıldıysa gerekir

/*
 Uygulama kodunu yeniden derlemeye veya canlıya (deploy) yeni bir sürüm çıkmaya gerek kalmadan, belirli özellikleri açıp kapatabilmenizi (toggle) sağlar.
*/
// Feature Management, uygulamanın belirli bölümlerini veya özelliklerini dinamik olarak yönetmenizi sağlayan bir özelliktir.

builder.Services.AddFeatureManagement()
                 .AddFeatureFilter<BrowserCustomFilter>(); // BrowserCustomFilter, tarayıcıya göre özelliği açıp kapatmak için kullanılan özel bir filtre.

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(app =>
    {
        app.SwaggerEndpoint("/swagger/v1/swagger.json", "AddFeatureManagement Use v1");
        app.RoutePrefix = "swagger"; // Swagger UI'yi kök dizinde (root) erişilebilir yapar.
    });

    app.UseCors(opt =>
    {
        opt.AllowAnyOrigin();
        opt.AllowAnyMethod();
        opt.AllowAnyHeader();
    });

    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
