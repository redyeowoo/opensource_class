using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneChanger : MonoBehaviour
{
    // FOOD 씬으로 이동
    public void LoadFoodScene()
    {
        SceneManager.LoadScene("FOOD");
    }

    // ExerciseScene 씬으로 이동
    public void LoadExerciseScene()
    {
        SceneManager.LoadScene("ExerciseScene");
    }
}
