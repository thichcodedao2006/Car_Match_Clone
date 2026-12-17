using Unity.VisualScripting;
using UnityEngine;


/*
 * Logic thực thi của một block 
 * **/
public class Block : MonoBehaviour
{
    public BlockData data;
    public Vector2 currentPosition;

    public void Init(BlockData data, Vector2Int pos, ColorPalette palette)
    {
        this.data = data;
        this.currentPosition = pos;
        GetComponentInChildren<Renderer>().material = palette.Get(data.color);
    }

}
