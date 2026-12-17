using UnityEngine;

/*
 * Chứa dữ liệu của 1 ô block (tương ứng 1 chiếc xe)
 * **/

public enum BlockColor
{
    RED,
    BLUE,
    YELLOW
}

public class BlockData 
{
    public BlockColor color;
    public bool moveable = true;
}
