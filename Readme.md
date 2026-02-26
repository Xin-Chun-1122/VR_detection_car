
# Stretch3 Unity

This Unity project uses **ROS#** to control stretch3 robot.  
**Unity version:** 2022.3.5f1  

---

## Real Robot Repository  

To control the real robot, use this Unity project alongside the real robot control project:  
➡️ [stretch](https://github.com/hrc-pme/stretch3)  

Refer to this repository for setup and running instructions for the real robot.  

---

## Check Setup 
1. Clone this repo on windows computer.  
You need to install git and setup ssh-key first.
```
git@github.com:hrc-pme/stretch3_unity.git
```
2. Open with unity hub (you will meet enter safe mode, just ignore it)
![Enter sa](./readme_img/safemode.png)
3. Refresh the plugin with NuGet
NuGet > Manage NuGet Packages > Installed > check OpenCvSharp4 & OpenCvSharp4.runtime.win is installed (if not press Refresh)  
Error of **pointcloud** scripts will disappear.
4. Check the scene is correct, for this tutorial use **stretch3_vr_control_demo**
5. Download the environment mesh model
[Model of Google drive](https://drive.google.com/drive/folders/1z9daO1ly1vcRpQ6pyFnzQ-yEdwSxvIlz?usp=drive_link)  
Find the model you need in your project name, or you need to find in All_model.   
Put the mesh in **Assests/model** folder.
6. Check **XXX_OOO_connector** IP is correctly setup 
![Check ip](./readme_img/check_ip.png)

---

## Scene hierarchy overview
```
stretch3_vr_control_demo
├── Directional Light
├── XR Interaction Manager
└── Stretch3_robot_base
    ├── real
    │   ├── stretch3_real
    │   ├── stretch3_real_connector
    │   ├── Pcs_head_connector
    │   └── Pcs_wrist_connector
    └── Control
        ├── stretch3_transparent
        └── stretch3_control_connector

```
1. Directional Light: light setup of unity project, check Shadow Type -> No shadows can lower down the CPU workload
2. XR Interaction Manager: the script of XR Interection
3. Stretch3_robot_base: the original parent GameObject of Stretch3 robot (Contain 3.1 real 3.2 Control)
```
    3.1 real  
        ├── stretch3_real: robot model micmic the real robot pose (import by URDF)  
        ├── stretch3_real_connector: ROS Connector to get robot jointstates, pose of real robot  
        ├── Pcs_head_connector: ROS Connector of head D435if RGBD camera and PCS   
        └── Pcs_wrist_connector: ROS Connector of wrist D4o5 RGBD camera and PCS  
    3.2 Control  
        ├── stretch3_transparent: robot model control by vr device (import by URDF)  
        └── stretch3_control_connector: send the cmd velocity, jointstate, gripper status of human control  
```
---

## For advance develop
Check readme of different function scripts in **Assets/Script**
1. [PointCloudStreaming](https://github.com/hrc-pme/stretch3_unity/tree/master/Assets/Script/PointCloudStreaming) 
2. [stretch_control](https://github.com/hrc-pme/stretch3_unity/tree/master/Assets/Script/stretch_control)
3. [vr_device](https://github.com/hrc-pme/stretch3_unity/tree/master/Assets/Script/vr_device)
3. [Hand_Tracking_control](https://github.com/hrc-pme/stretch3_unity/tree/master/Assets/Script/HandTracking_control)

