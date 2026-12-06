using System;
using System.Collections.Generic;

[Serializable]
public class SparseMatrixData
{
    public int MatrixSize { get; private set; }
    public List<int> VE { get; private set; }
    public List<int> LD { get; private set; }

    public int NonZeroCount
    {
        get { return VE.Count; }
    }

    public SparseMatrixData(int matrixSize, List<int> values, List<int> locations)
    {
        if (matrixSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(matrixSize));

        if (values == null || locations == null)
            throw new ArgumentNullException("Массивы VE и LD не могут быть null.");

        if (values.Count != locations.Count)
            throw new ArgumentException("Количество элементов VE и LD должно совпадать.");

        MatrixSize = matrixSize;
        VE = values;
        LD = locations;
    }
}
