using System;
using System.Collections.Generic;

public class SparseMatrixEditor
{
    private readonly SparseMatrixData data;

    public SparseMatrixEditor(SparseMatrixData sparseData)
    {
        if (sparseData == null)
            throw new ArgumentNullException(nameof(sparseData));

        data = sparseData;
        Scheme3Compressor.ValidatePackedData(data);
    }

    public int Size
    {
        get { return data.MatrixSize; }
    }

    public int NonZeroCount
    {
        get { return data.NonZeroCount; }
    }
    public bool TryFind(int row, int column, out int value)
    {
        ValidateCoordinates(row, column);

        int location = Scheme3Compressor.EncodeLocation(
            row - 1, column - 1, data.MatrixSize);

        int index = FindLocationIndex(location);

        if (index < 0)
        {
            value = 0;
            return false;
        }

        value = data.VE[index];
        return true;
    }
    public void Change(int row, int column, int newValue)
    {
        ValidateCoordinates(row, column);
        ValidateNonZeroValue(newValue);
        ValidateNotDiagonal(row, column);

        int firstLocation = ToLocation(row, column);
        int secondLocation = ToLocation(column, row);

        int firstIndex = FindLocationIndex(firstLocation);
        int secondIndex = FindLocationIndex(secondLocation);

        if (firstIndex < 0 || secondIndex < 0)
            throw new InvalidOperationException(
                "Нельзя изменить связь: один или оба элемента отсутствуют. Используйте Add.");

        data.VE[firstIndex] = newValue;
        data.VE[secondIndex] = newValue;

        Scheme3Compressor.ValidatePackedData(data);
    }
    public void Add(int row, int column, int value)
    {
        ValidateCoordinates(row, column);
        ValidateNonZeroValue(value);
        ValidateNotDiagonal(row, column);

        int firstLocation = ToLocation(row, column);
        int secondLocation = ToLocation(column, row);

        if (FindLocationIndex(firstLocation) >= 0 ||
            FindLocationIndex(secondLocation) >= 0)
        {
            throw new InvalidOperationException(
                "Связь уже существует. Используйте Change для изменения значения.");
        }
        InsertAtLocation(firstLocation, value);
        InsertAtLocation(secondLocation, value);

        Scheme3Compressor.ValidatePackedData(data);
    }
    public void Delete(int row, int column)
    {
        ValidateCoordinates(row, column);
        ValidateNotDiagonal(row, column);

        int firstLocation = ToLocation(row, column);
        int secondLocation = ToLocation(column, row);

        int firstIndex = FindLocationIndex(firstLocation);
        int secondIndex = FindLocationIndex(secondLocation);

        if (firstIndex < 0 || secondIndex < 0)
            throw new InvalidOperationException(
                "Нельзя удалить связь: один или оба элемента отсутствуют.");
        if (firstIndex > secondIndex)
        {
            RemoveAt(firstIndex);
            RemoveAt(secondIndex);
        }
        else
        {
            RemoveAt(secondIndex);
            RemoveAt(firstIndex);
        }

        Scheme3Compressor.ValidatePackedData(data);
    }

    private int ToLocation(int row, int column)
    {
        return Scheme3Compressor.EncodeLocation(
            row - 1, column - 1, data.MatrixSize);
    }
    private int FindLocationIndex(int location)
    {
        return data.LD.BinarySearch(location);
    }

    private void InsertAtLocation(int location, int value)
    {
        int index = data.LD.BinarySearch(location);

        if (index >= 0)
            throw new InvalidOperationException("Такая позиция LD уже существует.");

        index = ~index;

        data.LD.Insert(index, location);
        data.VE.Insert(index, value);
    }

    private void RemoveAt(int index)
    {
        data.LD.RemoveAt(index);
        data.VE.RemoveAt(index);
    }

    private void ValidateCoordinates(int row, int column)
    {
        if (row < 1 || row > data.MatrixSize ||
            column < 1 || column > data.MatrixSize)
        {
            throw new ArgumentOutOfRangeException(
                "Координаты должны находиться в диапазоне от 1 до " +
                data.MatrixSize + ".");
        }
    }

    private static void ValidateNonZeroValue(int value)
    {
        if (value == 0)
            throw new ArgumentException(
                "Для добавления или изменения требуется ненулевое значение. " +
                "Чтобы убрать связь, используйте Delete.");
    }

    private static void ValidateNotDiagonal(int row, int column)
    {
        if (row == column)
            throw new InvalidOperationException(
                "Петли не поддерживаются в используемой модели графа.");
    }
}
