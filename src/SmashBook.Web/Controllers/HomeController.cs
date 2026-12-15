using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SmashBook.Web.ViewModels;

namespace SmashBook.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();

    public IActionResult HttpStatus(int code)
    {
        Response.StatusCode = code is >= 400 and <= 599 ? code : 404;
        return View(Response.StatusCode);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
