using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base class for components that use LLM models.
/// Provides shared model selection and configuration.
/// </summary>
public class LLMModelConfig : MonoBehaviour
{
    public enum ModelType
    {
        [InspectorName("Qwen 3 VL 30B Instruct (fp8)")]  qwen3_vl_30b_instruct_fp8,
        [InspectorName("Gemma 3 27B")]                    gemma3_27b,
        [InspectorName("GPT-5.4")]                        gpt_5_4,
        [InspectorName("GPT-6 Luna")]                     gpt_6_luna,
        [InspectorName("GPT-6 Luna (high reasoning)")]    gpt_6_luna_high,
        [InspectorName("GPT-6 Luna (low reasoning)")]     gpt_6_luna_low,
    }

    public enum ServerTarget { Server1 = 1, Server2 = 2, Server3 = 3 }

    // Maps enum to the --served-model-name used when starting the vLLM server
    private static readonly Dictionary<ModelType, string> ModelNameMap = new Dictionary<ModelType, string>
    {
        { ModelType.qwen3_vl_30b_instruct_fp8,  "qwen3_vl_30b_instruct_fp8" },
        { ModelType.gemma3_27b,                  "gemma3_27b" },
        { ModelType.gpt_5_4,                     "gpt-5.4" },
        { ModelType.gpt_6_luna,                  "gpt-6-luna" },
        { ModelType.gpt_6_luna_high,             "gpt-6-luna-high" },
        { ModelType.gpt_6_luna_low,              "gpt-6-luna-low" },
    };

    // --- Inspector Fields ---
    [Header("Model Settings")]
    [Tooltip("Model to use. Must match --served-model-name on the vLLM server.")]
    public ModelType modelSelection = ModelType.qwen3_vl_30b_instruct_fp8;

    [Tooltip("Which proxy server to route this model to.")]
    public ServerTarget serverTarget = ServerTarget.Server1;

    [HideInInspector]
    public string generationModel;

    /// <summary>The model name string sent to the proxy (matches --served-model-name).</summary>
    public string modelName
    {
        get
        {
            if (!ModelNameMap.ContainsKey(modelSelection))
                modelSelection = ModelType.qwen3_vl_30b_instruct_fp8;
            return ModelNameMap[modelSelection];
        }
    }

    /// <summary>
    /// Override model and server at runtime, refreshing the cached generationModel string.
    /// Call this before starting a simulation to ensure the correct model is used.
    /// </summary>
    public void SetModel(ModelType model, ServerTarget server)
    {
        modelSelection = model;
        serverTarget   = server;
        generationModel = modelName;
    }

    // --- Unity Callbacks ---
    protected virtual void Awake()
    {
        generationModel = modelName;
    }

    protected virtual void OnValidate()
    {
        generationModel = modelName;
    }
}
