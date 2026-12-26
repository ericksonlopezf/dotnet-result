// Copyright © Erickson Lopez. MIT License.
using System.Threading.Tasks;

namespace EricksonLopez.Result.Showcase;

/// <summary>
/// Represents an executable pedagogical level in the Result Showcase.
/// </summary>
public interface ILevel
{
    /// <summary>Gets the zero-based pedagogical level index.</summary>
    int LevelNumber { get; }

    /// <summary>Gets the human-readable level title.</summary>
    string Title { get; }

    /// <summary>Executes the level demonstrations asynchronously.</summary>
    Task RunAsync();
}
