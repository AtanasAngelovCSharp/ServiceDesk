using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using ServiceDesk.Common;

namespace ServiceDesk.Tests.Infrastructure;

public static class ControllerTestHelper
{
    // Gives the controller a logged-in user and a working TempData, as MVC does for a real request
    public static T WithUser<T>(this T controller, string userId, bool isAdministrator = false)
        where T : Controller
    {
        var claims = new List<Claim> { new Claim(ClaimTypes.NameIdentifier, userId) };
        if (isAdministrator)
        {
            claims.Add(new Claim(ClaimTypes.Role, RoleConstants.AdministratorRoleName));
        }

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
        };

        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
        return controller;
    }
}
