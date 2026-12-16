// registering allowed prefixes in all endpoints

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace codegen.shared.services;

public sealed class ApiModeConvention : IApplicationModelConvention
{
    private static readonly AttributeRouteModel[] Prefixes =
    {
        new(new RouteAttribute("")),          // prod
        new(new RouteAttribute("dev")),       // dev DB
        new(new RouteAttribute("dummy")),     // typed dummy DTOs
        new(new RouteAttribute("dummy_something")),  // secondary dummy mode if needed, and so on...
    };

    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        {
            var originals = controller.Selectors.Where(s => s.AttributeRouteModel != null).ToList();
            controller.Selectors.Clear();

            foreach (var ori in originals)
            {
                var route = ori.AttributeRouteModel;
                foreach (var prefix in Prefixes)
                    controller.Selectors.Add(new SelectorModel
                    {
                        AttributeRouteModel = AttributeRouteModel.CombineAttributeRouteModel(prefix, route)
                    });
            }
        }
    }
}
