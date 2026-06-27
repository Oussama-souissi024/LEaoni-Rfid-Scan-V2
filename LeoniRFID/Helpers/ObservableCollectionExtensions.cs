using System.Collections.ObjectModel;

namespace LeoniRFID.Helpers;

/// <summary>
/// Extension methods for ObservableCollection to eliminate the repeated
/// Clear-then-foreach-Add pattern found across all ViewModels.
/// </summary>
public static class ObservableCollectionExtensions
{
    /// <summary>
    /// Clears the collection and repopulates it with the given items.
    /// Replaces the repeated pattern:
    ///   collection.Clear();
    ///   foreach (var item in items) collection.Add(item);
    /// </summary>
    public static void ReplaceWith<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
    {
        collection.Clear();
        foreach (var item in items)
            collection.Add(item);
    }
}
