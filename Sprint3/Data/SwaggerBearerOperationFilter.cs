using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Sprint3.DTOs;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Sprint3.Data;

public class SwaggerBearerOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                }] = []
            });
            AdicionarErro("401", "Token ausente, inválido ou expirado.");
        }

        AdicionarErro("500", "Falha interna do servidor.");

        void AdicionarErro(string codigo, string descricao)
        {
            operation.Responses.TryAdd(codigo, new OpenApiResponse
            {
                Description = descricao,
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["application/problem+json"] = new()
                    {
                        Schema = context.SchemaGenerator.GenerateSchema(typeof(ProblemDetails), context.SchemaRepository)
                    }
                }
            });
        }
    }
}

public class SwaggerValorMovimentacaoFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type != typeof(ValorMovimentacaoDto))
            return;

        schema.Properties["valor"].Description = "Valor positivo em reais. Use ponto para milhares e vírgula para centavos.";
        schema.Properties["valor"].Pattern = ValorMovimentacaoDto.FormatoReais;
        schema.Example = new OpenApiObject { ["valor"] = new OpenApiString("5.000,50") };
        schema.Properties["valorCentavos"] = new OpenApiSchema
        {
            Description = "Campo legado em centavos. Envie apenas este campo ou o campo valor.",
            Deprecated = true,
            OneOf =
            [
                new OpenApiSchema { Type = "integer", Format = "int64", Minimum = 1 },
                new OpenApiSchema { Type = "string", Pattern = "^[0-9]{1,19}$" }
            ]
        };
    }
}
