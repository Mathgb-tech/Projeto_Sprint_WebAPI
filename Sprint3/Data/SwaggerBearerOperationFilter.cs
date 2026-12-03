using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

        schema.Required.Add("valorCentavos");
        schema.Properties["valorCentavos"] = new OpenApiSchema
        {
            Description = "Valor positivo em centavos. Use texto decimal para preservar toda a precisão no JavaScript.",
            OneOf =
            [
                new OpenApiSchema { Type = "integer", Format = "int64", Minimum = 1 },
                new OpenApiSchema { Type = "string", Pattern = "^[0-9]{1,19}$" }
            ]
        };
    }
}
