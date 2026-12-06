using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);




#region Conexion con la DB-PostgreSQL
builder.Services.AddDbContext<ChanguitoDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));


#endregion


#region INYECCIÓN DE DEPENDENCIAS - REPOSITORIOS Y UNIT OF WORK


#endregion


#region INYECCIÓN DE DEPENDENCIAS - SERVICIOS (Lógica de Negocio)


#endregion




// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
