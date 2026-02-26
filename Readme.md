
# 雙相機 RGB-D 融合拼接 — 汽車辨識系統

本 Unity 專案透過 **ROS#** 接收雙台 Intel RealSense D435（640×480）相機的 RGB 與深度影像，  
在 Unity 端進行點雲融合拼接，並實現寬視野場景下的汽車辨識。

**Unity 版本：** 2022.3.5f1

---

## 系統架構概述

```
ROS (robot端)
  ├── 左相機 (D435) → /cam1/rgb/image_raw/compressed
  │                  → /cam1/depth/image_raw/compressedDepth
  │                  → /unity/cam1/rgb/camera_info
  └── 右相機 (D435) → /cam2/rgb/image_raw/compressed
                     → /cam2/depth/image_raw/compressedDepth

Unity 端
  ├── RGBDMerger (左相機，isLeftCamera = true)
  │     ├── 接收左相機 RGB + Depth → 建立左機點雲
  │     ├── 接收右機的 RGBDMerger → FuseWithYawRotation()
  │     │     ├── 左相機外翻 -5° (leftYawDeg)
  │     │     ├── 右相機外翻 +5° (rightYawDeg)
  │     │     ├── 右相機位移偏移 +0.48m (X軸)
  │     │     └── 智能去重：重疊點過濾 (deduplicationThreshold = 0.08m)
  │     └── 輸出融合點雲 GetPCL() / GetPCLColor()
  │
  ├── RGBDMerger (右相機，isLeftCamera = false)
  │     └── 接收右相機 RGB + Depth → 建立右機點雲（供左機融合使用）
  │
  └── RGBDRender
        ├── 從左機 RGBDMerger 取得融合點雲
        ├── 透過 Unity ParticleSystem 渲染點雲（Billboard 模式）
        └── 固定更新間隔（updateInterval = 0.5s）確保完整密度
```

---

## 核心腳本說明

### `RGBDMerger.cs` — 雙相機點雲融合

| 功能 | 說明 |
|------|------|
| RGB-D 解碼 | 支援多種 ROS compressedDepth 格式（8-byte/12-byte header、JPEG SOI 修復、PNG 掃描） |
| 深度格式轉換 | 自動判斷 CV_32FC1 / CV_16UC1 / CV_8UC1 / CV_8UC3，統一轉為 16UC1 (mm) |
| 點雲建立 | 根據相機內參 (fx, fy, cx, cy) 將像素反投影為 3D 座標 |
| 遠距填補 | 深度為 0 或超過 `farThreshold` 時採用 `fixedDepthForFar` 固定距離（保留 RGB 完整覆蓋） |
| 雙機融合 | 左機主導融合，右機點雲加上位移偏移後合併，並以智能去重避免重疊 |
| 外翻旋轉 | 左 -5°、右 +5° Yaw 旋轉，擴大整體水平視野、避免中央重疊 |

**Inspector 主要參數：**

```
isLeftCamera          = true（左機執行融合輸出）
rightCameraOffset     = (0.48, 0, 0)（右相機相對左相機水平偏移，單位 m）
enableDualCameraFusion = true
leftYawDeg / rightYawDeg = -5° / +5°
fx=452.87, fy=452.68, cx=320, cy=240（D435 預設內參，可由 camera_info 覆蓋）
downsample            = 1（全解析度，約 30 萬點/機）
farThreshold          = 10.0 m
fixedDepthForFar      = 10.0 m
MinDepthMm            = 200（最近有效深度 mm）
enableSmartDeduplication = true
deduplicationThreshold   = 0.08 m
```

---

### `RGBDRender.cs` — 點雲粒子渲染

| 功能 | 說明 |
|------|------|
| 資料來源 | 指向左機的 `RGBDMerger`，呼叫 `GetPCL()` / `GetPCLColor()` |
| 渲染方式 | Unity `ParticleSystem`，Billboard 對齊視角，最多 500,000 粒子 |
| 更新節奏 | 固定間隔（`updateInterval = 0.5s`），每次送出完整點雲 |
| 自動 FPS 保護 | `autoOptimizeFPS = false`（預設關閉，優先保持完整密度） |

**Inspector 主要參數：**

```
pointCloudScale  = 1.0（點雲整體縮放）
pointSize        = 0.012（粒子大小）
baseAlpha        = 1.0（透明度）
colorBoost       = 1.0（顏色增益）
updateInterval   = 0.5 s（0.33~0.50 建議範圍）
```

---

## 環境需求與安裝

1. **Clone 此 repo**（Windows）  
   需先安裝 Git 並設定 SSH Key：
   ```bash
   git clone <your-repo-url>
   ```

2. **以 Unity Hub 開啟專案**  
   Unity 版本：`2022.3.5f1`（遇到 Safe Mode 警告直接忽略）

3. **安裝 NuGet 套件**  
   `NuGet > Manage NuGet Packages > Installed`  
   確認以下套件已安裝（未安裝請按 Refresh）：
   - `OpenCvSharp4`
   - `OpenCvSharp4.runtime.win`

4. **設定 ROS 連線 IP**  
   在 Inspector 中找到 `RosConnector` 元件，填入 ROS 機器端的正確 IP 位址。

5. **設定 ROS Topics**  
   依照實際相機 topic 設定以下欄位：
   - `rgbImageSub` → RGB 壓縮影像訂閱器
   - `depthImageSub` → 深度壓縮影像訂閱器
   - `cameraInfoTopic` → `/unity/cam1/rgb/camera_info`

---

## Scene Hierarchy 範例

```
Scene
├── LeftCamera_GameObject
│   ├── RGBDMerger (isLeftCamera = true)
│   │     ├── rgbImageSub  → ImageSubscriberPointCloud (cam1 RGB)
│   │     ├── depthImageSub → DepthImageSubscriber (cam1 Depth)
│   │     └── rightCameraMerger → 指向右機 RGBDMerger
│   └── RGBDRender
│         └── subscriber → 指向左機 RGBDMerger
│
└── RightCamera_GameObject
    └── RGBDMerger (isLeftCamera = false)
          ├── rgbImageSub  → ImageSubscriberPointCloud (cam2 RGB)
          └── depthImageSub → DepthImageSubscriber (cam2 Depth)
```

---

## 效能調校建議

| 需求 | 建議設定 |
|------|---------|
| 最高點雲密度 | `downsample = 1`，`autoPointBudget = false` |
| 降低 CPU 負擔 | `downsample = 2`（點數降至約 1/4） |
| 更新速度優先 | `updateInterval = 0.1~0.2` |
| 密度優先（接受延遲） | `updateInterval = 0.5~1.0` |
| 較大雙機間距 | 調整 `rightCameraOffset.x` 為實際測量間距（m） |

---

## 相關腳本

- `Assets/Script/PointCloudStreaming/RGBDMerger.cs` — 雙相機 RGBD 融合核心
- `Assets/Script/PointCloudStreaming/RGBDRender.cs` — 點雲粒子渲染器
- `Assets/Script/PointCloudStreaming/ImageSubscriberPointCloud.cs` — RGB 影像 ROS 訂閱器
- `Assets/Script/PointCloudStreaming/DepthImageSubscriber.cs` — 深度影像 ROS 訂閱器
