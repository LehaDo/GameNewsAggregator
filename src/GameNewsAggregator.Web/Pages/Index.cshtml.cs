using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GameNewsAggregator.Web.Pages;

public class IndexModel : PageModel
{
    public string GameName { get; set; } = "Butcher Hero";
    public string ApiBaseUrl { get; set; } = "https://localhost:57222";

    public IndexModel(IConfiguration config)
    {
        ApiBaseUrl = config["ApiBaseUrl"]?.TrimEnd('/') ?? ApiBaseUrl;
    }

    public void OnGet(string? game)
    {
        if (!string.IsNullOrWhiteSpace(game))
            GameName = game;
    }
}
