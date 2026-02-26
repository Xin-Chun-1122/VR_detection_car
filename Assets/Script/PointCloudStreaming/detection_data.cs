using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RosSharp.RosBridgeClient;
using RosSharp.RosBridgeClient.MessageTypes.Std;
using System;
using System.IO;

public class DetectionDataReceiver : UnitySubscriber<RosSharp.RosBridgeClient.MessageTypes.Std.String>
{
    [Header("檢測數據記錄")]
    public bool saveDetectionLog = true;
    public string logFileName = "detection_log.json";
    
    [Header("調試資訊")]
    public bool showDebugInfo = true;
    public int receivedMessages = 0;
    public int savedDetections = 0;
    
    private List<DetectionData> detectionHistory = new List<DetectionData>();
    
    protected override void Start()
    {
        base.Start();
        Debug.Log("DetectionDataReceiver: 開始接收Orin檢測數據");
        Debug.Log("DetectionDataReceiver: 訂閱話題 - " + Topic);
    }
    
    protected override void ReceiveMessage(RosSharp.RosBridgeClient.MessageTypes.Std.String message)
    {
        receivedMessages++;
        
        if (showDebugInfo)
        {
            Debug.Log($"DetectionDataReceiver: 收到訊息 #{receivedMessages}");
            Debug.Log($"DetectionDataReceiver: 訊息內容長度: {message.data.Length}");
        }
        
        try
        {
            // 解析JSON數據
            DetectionMessage detectionMsg = JsonUtility.FromJson<DetectionMessage>(message.data);
            
            if (detectionMsg == null)
            {
                Debug.LogWarning("DetectionDataReceiver: JSON解析結果為null");
                return;
            }
            
            // 處理檢測數據
            ProcessDetectionData(detectionMsg);
            
            // 記錄到檔案（可選）
            if (saveDetectionLog)
            {
                SaveDetectionToLog(detectionMsg);
            }
            
        }
        catch (Exception e)
        {
            Debug.LogError($"DetectionDataReceiver: 檢測數據解析錯誤 - {e.Message}");
            Debug.LogError($"DetectionDataReceiver: 原始數據 - {message.data}");
        }
    }
    
    private void ProcessDetectionData(DetectionMessage data)
    {
        if (data.detections == null)
        {
            Debug.Log($"DetectionDataReceiver: 收到檢測 - {data.camera_id} - 0個物體 - 時間: {data.timestamp}");
            return;
        }
        
        Debug.Log($"DetectionDataReceiver: 收到檢測 - {data.camera_id} - {data.detections.Length}個物體 - 時間: {data.timestamp}");
        
        // 在這裡處理每個檢測結果
        foreach (var detection in data.detections)
        {
            Debug.Log($"DetectionDataReceiver: 檢測到 - {detection.class_name} (信心度: {detection.confidence:F2})");
            
            if (showDebugInfo)
            {
                Debug.Log($"  位置: [{detection.bbox[0]:F0}, {detection.bbox[1]:F0}, {detection.bbox[2]:F0}, {detection.bbox[3]:F0}]");
                Debug.Log($"  中心點: [{detection.center_pixel[0]:F0}, {detection.center_pixel[1]:F0}]");
            }
        }
    }
    
    private void SaveDetectionToLog(DetectionMessage data)
    {
        // 將數據加入歷史記錄
        DetectionData logData = new DetectionData
        {
            timestamp = data.timestamp,
            camera_id = data.camera_id,
            detections = data.detections,
            utc_time = data.utc_time,
            mission_elapsed = data.mission_elapsed
        };
        
        detectionHistory.Add(logData);
        savedDetections++;
        
        // 每50筆記錄就存檔一次
        if (detectionHistory.Count % 50 == 0)
        {
            WriteLogToFile();
        }
    }
    
    private void WriteLogToFile()
    {
        try
        {
            DetectionLogWrapper wrapper = new DetectionLogWrapper 
            { 
                detections = detectionHistory.ToArray(),
                total_count = detectionHistory.Count,
                last_updated = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };
            
            string jsonLog = JsonUtility.ToJson(wrapper, true);
            string filePath = Path.Combine(Application.persistentDataPath, logFileName);
            File.WriteAllText(filePath, jsonLog);
            
            Debug.Log($"DetectionDataReceiver: 檢測記錄已保存 - {detectionHistory.Count}筆記錄");
            Debug.Log($"DetectionDataReceiver: 檔案位置 - {filePath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"DetectionDataReceiver: 保存記錄失敗 - {e.Message}");
        }
    }
    
    void OnApplicationQuit()
    {
        // 程式結束時保存所有記錄
        if (detectionHistory.Count > 0)
        {
            WriteLogToFile();
            Debug.Log($"DetectionDataReceiver: 程式結束 - 最終保存了{detectionHistory.Count}筆記錄");
        }
    }
    
    // 手動保存功能 - 可在Inspector中呼叫
    [ContextMenu("手動保存記錄")]
    public void ManualSave()
    {
        if (detectionHistory.Count > 0)
        {
            WriteLogToFile();
        }
        else
        {
            Debug.Log("DetectionDataReceiver: 沒有記錄可保存");
        }
    }
    
    // 清除記錄功能
    [ContextMenu("清除記錄")]
    public void ClearHistory()
    {
        detectionHistory.Clear();
        receivedMessages = 0;
        savedDetections = 0;
        Debug.Log("DetectionDataReceiver: 記錄已清除");
    }
    
    // 顯示記錄統計
    [ContextMenu("顯示統計")]
    public void ShowStats()
    {
        Debug.Log($"DetectionDataReceiver 統計:");
        Debug.Log($"  收到訊息: {receivedMessages}");
        Debug.Log($"  保存記錄: {savedDetections}");
        Debug.Log($"  記錄總數: {detectionHistory.Count}");
        Debug.Log($"  檔案位置: {Path.Combine(Application.persistentDataPath, logFileName)}");
    }
}

// 數據結構定義
[System.Serializable]
public class DetectionMessage
{
    public string camera_id;
    public double timestamp;
    public string utc_time;
    public double mission_elapsed;
    public Detection[] detections;
    public FlightIntegration flight_integration;
}

[System.Serializable]
public class Detection
{
    public string class_name;
    public int class_id;
    public float confidence;
    public float[] bbox;           // [x1, y1, x2, y2]
    public float[] center_pixel;   // [center_x, center_y]
    public string camera_id;
    public double timestamp;
    public double mission_time;
}

[System.Serializable]
public class FlightIntegration
{
    public bool enabled;
    public string sync_method;
    public string time_format;
}

[System.Serializable]
public class DetectionData
{
    public double timestamp;
    public string camera_id;
    public Detection[] detections;
    public string utc_time;
    public double mission_elapsed;
}

[System.Serializable]
public class DetectionLogWrapper
{
    public DetectionData[] detections;
    public int total_count;
    public string last_updated;
}