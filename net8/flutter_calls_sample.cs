// Trimmed reference slice of the Flutter Dart endpoint generator (fail-loud reflection)

using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace codegen.shared.integrations.flutter;

public static class Flutter_calls
{
    public static ActionResult GetAll()
    {
        var result = new StringBuilder();
        result.AppendLine("/// Generated directly by .NET API. DO NOT EDIT manually.");
        result.AppendLine("class API_calls {");
        result.AppendLine("  API_calls._(); // static access only");

        foreach (var controller in Flutter_integration.Controllers())
        {
            if (controller.IsDevTools()) continue;
            if (!controller.IsGenerateFlutter()) continue; // only [Generator_flutter] controllers

            foreach (var method in controller.Methods())
            {
                // Fail entire generation if even one endpoint breaks contract rules
                if (method.IsAttributeNull())
                    return new Err500($"{method.Name} HAVE NO HTTP ATTRIBUTE, fix it!");

                if (!method.IsRegistered(controller))
                    return new Err500($"{controller.EndpointOf(method)} NOT REGISTERED in AppRoute, fix it!");

                // ... inspects [NeedToken], [FromBody]/[FromQuery], Task<ActionResult<T>>,
                // and emits strongly-typed Dio call + Dart return DTO
            }
        }

        result.AppendLine("}");
        return new ContentResult { Content = result.ToString(), ContentType = "text/plain" };
    }
}
