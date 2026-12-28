using RedFilter.Models;
namespace RedFilter.Core;
public static class Profiles
{
    public static readonly IReadOnlyDictionary<string,FilterState> BuiltIns = new Dictionary<string,FilterState>(StringComparer.OrdinalIgnoreCase) {
      ["Deep Red Night"] = new(true,false,ColorMode.Red,100,55,50,true,55),
      ["Comfortable Reading"] = new(true,false,ColorMode.Warmth,100,75,42,true,20),
      ["Amber Night"] = new(true,false,ColorMode.Warmth,100,75,92,true,50),
      ["Monochrome"] = new(true,true,ColorMode.None,100,75,50,false,50),
      ["Warm Monochrome"] = new(true,true,ColorMode.Warmth,100,75,50,false,50)
    };
}
