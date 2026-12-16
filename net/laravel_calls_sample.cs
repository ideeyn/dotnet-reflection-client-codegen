// Trimmed reference slice of the Laravel PHP endpoint generator
// Deliberately isolated twin of Flutter_calls (NOT shared) so web changes never break Flutter output.

using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace codegen.shared.integrations.laravel;

public static class Laravel_calls
{
    public static ActionResult GetAll()
    {
        var result = new StringBuilder();
        result.AppendLine("<?php");
        result.AppendLine("//! Generated directly by .NET API. DO NOT EDIT manually.");
        result.AppendLine("//! Emits route constants + @param PHPDoc contracts (admin writes its own Http:: calls).");
        result.AppendLine("final class ApiEndpoints {");

        foreach (var controller in Laravel_integration.Controllers())
        {
            if (controller.IsDevTools()) continue;
            if (!controller.IsGenerateLaravel()) continue; // only [Generator_laravel] controllers

            foreach (var method in controller.Methods())
            {
                if (method.IsAttributeNull())
                    return new Err500($"{method.Name} HAVE NO HTTP ATTRIBUTE, fix it!");

                if (!method.IsRegistered(controller))
                    return new Err500($"{controller.EndpointOf(method)} NOT REGISTERED in AppRoute, fix it!");

                // ... emits PHP const ROUTE_NAME = '...'; + @param docblocks for query/body fields
            }
        }

        result.AppendLine("}");
        return new ContentResult { Content = result.ToString(), ContentType = "text/plain" };
    }
}
