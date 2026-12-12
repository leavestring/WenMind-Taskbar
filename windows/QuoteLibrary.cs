using System;
using System.Collections.Generic;
using System.Linq;

namespace WenMind.Daily;

internal sealed class QuoteLibrary
{
    internal const int HistoryLimit = 50;
    private const string FavoritesName = "favorites.json";
    private const string HistoryName = "history.json";
    private readonly LocalState state;
    private readonly HashSet<string> favorites = new(StringComparer.Ordinal);
    private readonly bool historyUnreadable;
    private bool historyDirty;

    public IReadOnlyList<Quote> History { get; private set; }
    public IReadOnlyList<Quote> Favorites { get; private set; }
    public bool FavoritesUnreadable { get; }

    public QuoteLibrary(LocalState state)
    {
        this.state = state;
        Quote[] saved = state.Read<Quote[]>(FavoritesName, out bool failed) ?? [];
        FavoritesUnreadable = failed || saved.Any(q => !Quote.IsValid(q));
        Favorites = saved.Where(Quote.IsValid).Where(q => favorites.Add(q.Text)).ToArray();
        History = (state.Read<Quote[]>(HistoryName, out historyUnreadable) ?? [])
            .Where(Quote.IsValid).DistinctBy(q => q.Text).Take(HistoryLimit).ToArray();
    }

    public bool IsFavorite(Quote quote) => favorites.Contains(quote.Text);

    public bool ToggleFavorite(Quote quote)
    {
        // Never overwrite a collection we could not fully read.
        if (FavoritesUnreadable)
            return false;

        bool remove = IsFavorite(quote);
        Quote[] updated = remove
            ? Favorites.Where(q => q.Text != quote.Text).ToArray()
            : Favorites.Prepend(quote).ToArray();
        if (!state.Write(FavoritesName, updated))
            return false;

        Favorites = updated;
        if (remove)
            favorites.Remove(quote.Text);
        else
            favorites.Add(quote.Text);
        return true;
    }

    public bool Remember(Quote quote)
    {
        if (!historyDirty && History.FirstOrDefault() == quote)
            return !historyUnreadable;

        History = History.Where(q => q.Text != quote.Text).Prepend(quote).Take(HistoryLimit).ToArray();
        historyDirty = historyUnreadable || !state.Write(HistoryName, History);
        return !historyDirty;
    }

    public IEnumerable<Quote> Search(bool favoritesOnly, string query)
    {
        string term = query.Trim();
        var list = favoritesOnly ? Favorites : History;
        return term.Length == 0 ? list : list.Where(q => Matches(q.Text) || Matches(q.Author) || Matches(q.Work));

        bool Matches(string value) => value.Contains(term, StringComparison.OrdinalIgnoreCase);
    }
}
