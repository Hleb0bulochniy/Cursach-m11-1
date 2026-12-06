using UnityEngine;

public class testscript : MonoBehaviour
{
    [SerializeField] public SparseMatrixEditorController sparseMatrixEditorController;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void TestFindExample()
    {
        sparseMatrixEditorController.FindExample(69,71);
    }
}
