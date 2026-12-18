using Microsoft.AspNetCore.Mvc;

namespace FileShare.Api.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => Redirect("/Auth/Login");
}

[Route("Auth")]
public class AuthWebController : Controller
{
    [HttpGet("Register")]
    public IActionResult Register() => View("~/Views/Auth/Register.cshtml");

    [HttpGet("Login")]
    public IActionResult Login() => View("~/Views/Auth/Login.cshtml");
}

[Route("Files")]
public class FilesWebController : Controller
{
    [HttpGet("")]
    [HttpGet("Index")]
    public IActionResult Index() => View("~/Views/Files/Index.cshtml");

    [HttpGet("Upload")]
    public IActionResult Upload() => View("~/Views/Files/Upload.cshtml");

    [HttpGet("{id}")]
    public IActionResult Details(Guid id)
    {
        ViewBag.FileId = id;
        return View("~/Views/Files/Details.cshtml");
    }
}

[Route("Share")]
public class ShareWebController : Controller
{
    [HttpGet("Download/{token}")]
    [HttpGet("{token}")]
    public IActionResult Download(string token)
    {
        ViewBag.Token = token;
        return View("~/Views/Share/Download.cshtml");
    }
}

[Route("Admin")]
public class AdminWebController : Controller
{
    [HttpGet("")]
    [HttpGet("Index")]
    public IActionResult Index() => View("~/Views/Admin/Index.cshtml");
}