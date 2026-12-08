// Global action filter: guarantees every 2xx response matches its declared ActionResult<T>
// so generated Flutter/Laravel clients never receive an unexpected DTO shape at runtime.

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace codegen.shared.services;

public sealed class ForceEndpointReturnTypeDeclaration : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();
        if (context.ActionDescriptor is not ControllerActionDescriptor cad) return;
        var method = cad.MethodInfo;

        var ret = method.ReturnType;
        if (ret.IsGenericType)
        {
            var def = ret.GetGenericTypeDefinition();
            if (def == typeof(Task<>) || def == typeof(ValueTask<>))
                ret = ret.GetGenericArguments()[0];
        }

        Type? declared = null;
        if (ret.IsGenericType && ret.GetGenericTypeDefinition() == typeof(ActionResult<>))
            declared = ret.GetGenericArguments()[0];

        if (declared == null) return;

        object? value = executed.Result switch
        {
            ObjectResult o when o.StatusCode is null || (o.StatusCode >= 200 && o.StatusCode < 300) => o.Value,
            JsonResult j => j.Value,
            ContentResult c when c.StatusCode is null || (c.StatusCode >= 200 && c.StatusCode < 300) => c.Content,
            _ => null
        };

        if (value == null) return;
        if (value is Failure_DTO { is_success: false }) return; // shared 2xx business failure is always allowed

        var actualType = value.GetType();
        if (!declared.IsAssignableFrom(actualType))
        {
            executed.Result = new Err500(
                $"// ActionResult mismatch on {method.Name}: declared [{declared.Name}], returned [{actualType.Name}]");
        }
    }
}
