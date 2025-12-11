using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.InferenceEngine;

public class FoodCalorieSentis : MonoBehaviour
{
    [Header("Model & Labels")]
    public ModelAsset modelAsset;   // ONNX drag
    public TextAsset classesText;   // classes.txt drag

    [Header("UI & Camera")]
    public RawImage cameraPreview;  // Camera preview RawImage
    public TMP_Text resultText;     // Result text

    [Header("Optional Test Image (Editor Only)")]
    public Texture2D testImage;     // For editor testing

    // ===== Inference Engine =====
    Model runtimeModel;
    Worker worker;

    // ===== Data =====
    string[] labels;
    Dictionary<string, float> calorieTable;
    WebCamTexture camTexture;

    const int INPUT_W = 224;
    const int INPUT_H = 224;

    // if max softmax probability < this, we say "not a known food"
    const float CONFIDENCE_THRESHOLD = 0.60f;

    void Awake()
    {
        // 1) Load labels
        if (classesText == null)
        {
            Debug.LogError("classesText (Food-101 label file) is not assigned.");
            return;
        }
        labels = classesText.text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

        // 2) Load model
        if (modelAsset == null)
        {
            Debug.LogError("modelAsset (ONNX model) is not assigned.");
            return;
        }
        runtimeModel = ModelLoader.Load(modelAsset);

        // 3) Create worker (CPU first; you can switch to GPUCompute later)
        worker = new Worker(runtimeModel, BackendType.CPU);
        // worker = new Worker(runtimeModel, BackendType.GPUCompute);

        // 4) Calorie table
        calorieTable = new Dictionary<string, float>()
        {
            // 0–10
            { "apple_pie",              320f }, // 1 slice
            { "baby_back_ribs",         600f }, // 1 serving
            { "baklava",                330f }, // 1 piece
            { "beef_carpaccio",         220f }, // plate
            { "beef_tartare",           260f }, // plate
            { "beet_salad",             160f }, // bowl
            { "beignets",               260f }, // 2 pcs
            { "bibimbap",               550f }, // 1 bowl
            { "bread_pudding",          300f }, // 1 slice
            { "breakfast_burrito",      500f }, // 1 burrito
            { "bruschetta",             180f }, // 2 slices

            // 11–20
            { "caesar_salad",           330f }, // with dressing
            { "cannoli",                220f }, // 1 piece
            { "caprese_salad",          220f },
            { "carrot_cake",            350f }, // 1 slice
            { "ceviche",                200f },
            { "cheesecake",             380f }, // 1 slice
            { "cheese_plate",           450f },
            { "chicken_curry",          500f }, // with rice
            { "chicken_quesadilla",     520f },
            { "chicken_wings",          430f }, // 6 wings

            // 21–30
            { "chocolate_cake",         370f },
            { "chocolate_mousse",       280f },
            { "churros",                260f }, // 3 pcs
            { "clam_chowder",           250f }, // 1 bowl
            { "club_sandwich",          480f },
            { "crab_cakes",             320f }, // 2 pcs
            { "creme_brulee",           320f },
            { "croque_madame",          520f },
            { "cup_cakes",              260f }, // 1 pc
            { "deviled_eggs",           130f }, // 2 halves

            // 31–40
            { "donuts",                 280f }, // 1 donut
            { "dumplings",              260f }, // 6 pcs
            { "edamame",                190f }, // 1 bowl
            { "eggs_benedict",          450f },
            { "escargots",              220f },
            { "falafel",                330f }, // with pita
            { "filet_mignon",           450f }, // 200g
            { "fish_and_chips",         700f },
            { "foie_gras",              420f },
            { "french_fries",           360f }, // medium

            // 41–50
            { "french_onion_soup",      280f },
            { "french_toast",           350f },
            { "fried_calamari",         420f },
            { "fried_rice",             520f },
            { "frozen_yogurt",          200f }, // 1 cup
            { "garlic_bread",           220f }, // 2 slices
            { "gnocchi",                420f },
            { "greek_salad",            260f },
            { "grilled_cheese_sandwich",420f },
            { "grilled_salmon",         430f }, // with sides

            // 51–60
            { "guacamole",              220f }, // with chips (small)
            { "gyoza",                  230f }, // 6 pcs
            { "hamburger",              520f },
            { "hot_and_sour_soup",      180f },
            { "hot_dog",                320f },
            { "huevos_rancheros",       420f },
            { "hummus",                 260f }, // with pita
            { "ice_cream",              220f }, // 2 scoops
            { "lasagna",                480f },
            { "lobster_bisque",         320f },

            // 61–70
            { "lobster_roll_sandwich",  550f },
            { "macaroni_and_cheese",    450f },
            { "macarons",               90f  }, // 1 pc
            { "miso_soup",              80f  },
            { "mussels",                260f },
            { "nachos",                 650f },
            { "omelette",               320f },
            { "onion_rings",            420f },
            { "oysters",                180f }, // 6 pcs
            { "pad_thai",               650f },

            // 71–80
            { "paella",                 520f },
            { "pancakes",               350f }, // 3 pcs with syrup
            { "panna_cotta",            280f },
            { "peking_duck",            600f },
            { "pho",                    450f },
            { "pizza",                  285f }, // 1 slice
            { "pork_chop",              480f },
            { "poutine",                740f },
            { "prime_rib",              650f },
            { "pulled_pork_sandwich",   550f },

            // 81–90
            { "ramen",                  500f },
            { "ravioli",                430f },
            { "red_velvet_cake",        380f },
            { "risotto",                420f },
            { "samosa",                 260f }, // 2 pcs
            { "sashimi",                220f },
            { "scallops",               260f },
            { "seaweed_salad",          120f },
            { "shrimp_and_grits",       520f },
            { "spaghetti_bolognese",    520f },

            // 91–100
            { "spaghetti_carbonara",    580f },
            { "spring_rolls",           220f }, // 3 pcs
            { "steak",                  600f }, // 250g
            { "strawberry_shortcake",   320f },
            { "sushi",                  320f }, // 8 pcs mix
            { "tacos",                  450f }, // 3 pcs
            { "takoyaki",               340f }, // 6 pcs
            { "tiramisu",               360f },
            { "tuna_tartare",           240f },
            { "waffles",                380f }, // with syrup
        };

    }

    void Start()
    {
        StartCoroutine(StartCamera());
    }

    System.Collections.IEnumerator StartCamera()
    {
        // Camera permission
        if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        }

        if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
        {
            Debug.LogError("WebCam permission was denied.");
            yield break;
        }

        if (WebCamTexture.devices.Length == 0)
        {
            Debug.LogError("No available camera devices.");
            yield break;
        }

        // Prefer back-facing camera
        WebCamDevice selected = WebCamTexture.devices[0];
        foreach (var dev in WebCamTexture.devices)
        {
            if (!dev.isFrontFacing)
            {
                selected = dev;
                break;
            }
        }

        camTexture = new WebCamTexture(selected.name, 640, 480, 30);
        if (cameraPreview != null)
        {
            cameraPreview.texture = camTexture;
            cameraPreview.material.mainTexture = camTexture;
        }
        camTexture.Play();

        Debug.Log($"Camera started: {selected.name} ({camTexture.width}x{camTexture.height})");
    }

    void OnDestroy()
    {
        worker?.Dispose();
        if (camTexture != null && camTexture.isPlaying)
            camTexture.Stop();
    }

    // Context menu: test with static image in editor
    [ContextMenu("Test Predict (Test Image)")]
    public void TestPredict()
    {
        PredictFromTexture(testImage);
    }

    // Called from button: camera → prediction
    public void PredictFromCamera()
    {
        if (camTexture == null || !camTexture.isPlaying)
        {
            Debug.LogError("Camera is not ready.");
            return;
        }

        int srcW = camTexture.width;
        int srcH = camTexture.height;
        if (srcW <= 0 || srcH <= 0)
        {
            Debug.LogError($"Invalid camera resolution: {srcW}x{srcH}");
            return;
        }

        // Center square crop
        int cropSize = Math.Min(srcW, srcH);
        int x = (srcW - cropSize) / 2;
        int y = (srcH - cropSize) / 2;

        Color[] block = camTexture.GetPixels(x, y, cropSize, cropSize);
        var cropped = new Texture2D(cropSize, cropSize, TextureFormat.RGB24, false);
        cropped.SetPixels(block);
        cropped.Apply();

        // Resize to 224x224 if needed
        Texture2D resized = cropped;
        if (cropSize != INPUT_W)
        {
            RenderTexture rt = RenderTexture.GetTemporary(INPUT_W, INPUT_H, 0, RenderTextureFormat.Default, RenderTextureReadWrite.Linear);
            Graphics.Blit(cropped, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            resized = new Texture2D(INPUT_W, INPUT_H, TextureFormat.RGB24, false);
            resized.ReadPixels(new Rect(0, 0, INPUT_W, INPUT_H), 0, 0);
            resized.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(cropped);
        }

        PredictFromTexture(resized);
    }

    public void PredictFromTexture(Texture2D texture)
    {
        if (texture == null)
        {
            Debug.LogError("Input texture is null.");
            return;
        }

        int width = texture.width;
        int height = texture.height;

        // ===== 1) Texture -> float[] (NCHW, normalized) =====
        Color[] pixels = texture.GetPixels();
        int imageSize = width * height;
        float[] data = new float[3 * imageSize];

        float meanR = 0.485f, meanG = 0.456f, meanB = 0.406f;
        float stdR = 0.229f, stdG = 0.224f, stdB = 0.225f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int idx = y * width + x;
                Color c = pixels[idx];

                float r = c.r;
                float g = c.g;
                float b = c.b;

                data[0 * imageSize + idx] = (r - meanR) / stdR;
                data[1 * imageSize + idx] = (g - meanG) / stdG;
                data[2 * imageSize + idx] = (b - meanB) / stdB;
            }
        }

        // ===== 2) Create Tensor<float> (NCHW: 1x3xH xW) =====
        TensorShape shape = new TensorShape(1, 3, height, width);
        using Tensor<float> inputTensor = new Tensor<float>(shape, data);

        // ===== 3) Run model =====
        worker.Schedule(inputTensor);

        // ===== 4) Get output tensor =====
        Tensor<float> outputTensor = worker.PeekOutput() as Tensor<float>;
        if (outputTensor == null)
        {
            Debug.LogError("Failed to get Tensor<float> from PeekOutput().");
            return;
        }

        // Download data to CPU
        float[] logits = outputTensor.DownloadToArray();

        if (logits == null || logits.Length == 0)
        {
            Debug.LogError("logits is empty (DownloadToArray() returned no data).");
            return;
        }

        // ===== 5) argmax =====
        int bestIndex = 0;
        float bestLogit = logits[0];
        for (int i = 1; i < logits.Length; i++)
        {
            if (logits[i] > bestLogit)
            {
                bestLogit = logits[i];
                bestIndex = i;
            }
        }

        // ===== 6) Compute softmax confidence =====
        //   prob_i = exp(logit_i - maxLogit) / sum_j exp(logit_j - maxLogit)
        float maxLogit = bestLogit;
        double sumExp = 0.0;
        for (int i = 0; i < logits.Length; i++)
        {
            sumExp += Math.Exp(logits[i] - maxLogit);
        }
        float bestProb = (float)(Math.Exp(bestLogit - maxLogit) / sumExp);

        string className = (bestIndex >= 0 && bestIndex < labels.Length)
            ? labels[bestIndex]
            : $"Index_{bestIndex}";

        string msg;

        // ===== 7) If confidence is too low → treat as "not food" =====
        if (bestProb < CONFIDENCE_THRESHOLD)
        {
            msg = $"Probably not a known Food-101 class.\n" +
                  $"Top guess: {className} (idx {bestIndex})\n" +
                  $"Confidence: {bestProb * 100f:F1}%\n" +
                  $"Calories cannot be estimated.";
        }
        else
        {
            // ===== 8) Calorie mapping =====
            float kcal;
            bool hasCalorie = calorieTable.TryGetValue(className, out kcal);

            msg = $"Pred: {className} (idx {bestIndex})\n" +
                  $"Confidence: {bestProb * 100f:F1}%";

            if (hasCalorie)
                msg += $"\nEstimated Calories: ~ {kcal} kcal";
            else
                msg += "\nCalories: Not found in calorie table. Please add it.";
        }

        Debug.Log(msg);
        if (resultText != null)
            resultText.text = msg;
    }
}
