using UnityEngine;

/*
 Lưu dữ liệu của một loại Cell trong lưới định sẵn
 */
public enum Type
{
    VOID,
    EMPTY,
    BLOCK
}

public class CellData
{
    public Type cellType = Type.BLOCK;
    public bool isExit;
    public BlockData occupant;

}
