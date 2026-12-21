using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class ShopController(
    CurrentUser current,
    ShopService shop
) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await current.GetAsync();
        if (user == null)
        {
            return RedirectToAction("Login", "Account");
        }

        var model = await shop.GetShopPageAsync(user);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Buy(string itemKey)
    {
        var (success, message) = await shop.PurchaseAsync(current.Id, itemKey);
        if (success)
        {
            TempData["Success"] = message;
        }
        else
        {
            TempData["Error"] = message;
        }

        return RedirectToAction("Index");
    }
}
