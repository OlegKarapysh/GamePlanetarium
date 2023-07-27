using GamePlanetarium.WebUI.Controllers;
using GamePlanetarium.WebUI.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GamePlanetarium.WebUI.UnitTests;

public class HomeControllerTest
{
    [Fact]
    public void Index_ShouldReturnViewResult()
    {
        // Arrange
        var sut = new HomeController();

        // Act
        var result = sut.Index();

        // Assert
        result.Should()!.BeOfType<ViewResult>();
    }

    [Fact]
    public void Error_ShouldReturnViewWithTraceIdentifier()
    {
        // Arrange
        var httpContext = new DefaultHttpContext { TraceIdentifier = "trace-123" };
        var sut = new HomeController
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        // Act
        var result = sut.Error();

        // Assert
        var viewResult = result.Should()!.BeOfType<ViewResult>().Subject;
        var model = viewResult.Model.Should()!.BeOfType<ErrorViewModel>().Subject;
        model.RequestId.Should()!.Be("trace-123");
        model.ShowRequestId.Should()!.BeTrue();
    }
}
