namespace CafeDuaHau.Models;

public record MenuDetailsViewModel(
    MenuItem Item, List<string> Photos, List<MenuReviewEntry> Reviews, bool CanReview, int? SelectedRating,
    Dictionary<int, int> RatingCounts, int Page, int PageCount);
