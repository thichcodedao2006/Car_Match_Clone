using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "CarMatch/Color Palette")]
public class ColorPalette : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public BlockColor color;
        public char symbol;       // ký tự trong LevelData, vd 'R'
        public Material material;
    }

    public Entry[] entries;

    Dictionary<BlockColor, Material> _materials;
    Dictionary<char, BlockColor> _symbols;

    void BuildCache()
    {
        _materials = new Dictionary<BlockColor, Material>();
        _symbols = new Dictionary<char, BlockColor>();
        foreach (var e in entries)
        {
            _materials[e.color] = e.material;
            _symbols[e.symbol] = e.color;
        }
    }

    public Material Get(BlockColor color)
    {
        if (_materials == null) BuildCache();
        return _materials.TryGetValue(color, out var m) ? m : null;
    }

    public bool TryParse(char symbol, out BlockColor color)
    {
        if (_symbols == null) BuildCache();
        return _symbols.TryGetValue(symbol, out color);
    }

    void OnValidate() { _materials = null; _symbols = null; } // sửa trong Inspector thì làm mới cache
}