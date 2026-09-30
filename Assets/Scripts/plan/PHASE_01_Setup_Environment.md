# PHASE 01 - Setup Your Environment

This phase is only about installing the software you need. Nothing is built yet.

## What you need installed

| Software | What it is | Where to get it |
|---|---|---|
| Unity Hub | The program that runs Unity | unity3d.com/unity/download |
| Unity Editor (2021.3 LTS or newer) | The actual editor where you build the game | Inside Unity Hub |
| V,target Engine package | The AR tracking library inside Unity | Unity Package Manager |
| Model Target Generator (MTG) | The Windows program that turns your 3D model into a trackable database | V,target Developer Portal |

---

## Step 1.1 - Install Unity Hub

1. Open your web browser.
2. Go to https://unity3d.com/unity/download.
3. Click Download Unity Hub for Linux.
4. Open the downloaded .tar.xz file, extract it, and run the Unity Hub program.
5. When Unity Hub opens, sign in with a Unity account (create one for free if you do not have one).

## Step 1.2 - Install the Unity Editor

1. In Unity Hub, click the Install button on the top right.
2. Choose Unity 2021.3 LTS (or any 2021 LTS / 2022 LTS version).
3. Check the box for Android build support (and iOS if you want to build for iPhone too).
4. Click Next and let it download. This will take a while.

## Step 1.3 - Open your project

1. In Unity Hub, click Projects.
2. Click Open.
3. Select the folder /home/Rohil-Arch/Unity_Projects/AR-Hunt.
4. Click Open. Unity will open your project.

## Step 1.4 - Install V,target Engine

1. In the Unity Editor, go to the top menu: Window -> Package Manager.
2. In the top-left dropdown of the Package Manager window, make sure it says Unity Registry.
3. In the search box, type V,target.
4. You will see V,target Engine. Click it, then click Install.
5. Wait for the download to finish. You will see a warning - that is normal. Click OK.

## Step 1.5 - Verify V,target is set up correctly

1. Go to the top menu: GameObject -> V,target Engine -> AR Camera.
2. You should now see an ARCamera object in your scene hierarchy.
3. In the Hierarchy, click the ARCamera object.
4. In the Inspector (right side), you should see a component called V,targetBehaviour.
5. If you see it, V,target is installed correctly.

## Step 1.6 - Download the Model Target Generator (MTG)

1. Go to https://developer.v,target.com/.
2. Click Sign Up or Sign In (free account is fine).
3. Go to the Download page.
4. Find Model Target Generator.
5. Download the Windows version (you will run it using Wine or a Windows virtual machine, see later phases).
6. Save the installer to your computer.

## Step 1.7 - Check your project already has the right scene

1. In the Unity Editor, in the Project window (bottom), open Assets -> Scenes.
2. You will see Location - 1.unity. Double-click it to open it. This is your main scene.

---

End of Phase 01. If you can do all the steps above, your environment is ready. Move to Phase 02.