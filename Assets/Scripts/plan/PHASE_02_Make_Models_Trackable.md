# PHASE 02 - Make Your 3D Models Trackable (Model Target Generation)

Your friend already created the 3D models and put them in the database. This phase is about turning those raw 3D models into Model Targets that V,target can track in the real world.

## What is a Model Target?

A Model Target is a special file that V,target uses to recognize a physical object. It is NOT just a 3D model. It contains:
- The 3D shape (geometry) of the object
- The exact size in meters
- A Guide View - the angle and distance from which the user should point their phone

You cannot just drag a .obj or .fbx file into Unity and expect it to be tracked. It must be processed by the Model Target Generator (MTG) first.

---

## Step 2.1 - Understand what you already have

1. In the Unity Editor, in the Project window, open Assets -> Models.
2. You should see your 3D model files (.obj, .fbx, or .glb).
3. If the folder is empty, ask your friend to put the models there.

## Step 2.2 - Check the model scale (CRITICAL)

V,target requires the 3D model to be exactly the same size as the real physical object, measured in meters.

1. Open your 3D model in a 3D viewer (Blender, or the one your friend used).
2. Check the dimensions. For example, if the real water valve is 30 cm wide, the model must be 0.3 units wide.
3. If the model is the wrong size, your friend must scale it so it matches the real object exactly.

## Step 2.3 - Run the Model Target Generator

Since you are on Arch Linux, the MTG is a Windows program. You have two options:

### Option A: Run MTG using Wine (easiest)

1. Install Wine on Arch:
   sudo pacman -S wine
2. Run the MTG installer through Wine:
   wine ModelTargetGenerator.exe
3. If the 3D viewport does not render correctly, use Option B.

### Option B: Run MTG in a Windows Virtual Machine

1. Download a Windows VM (VirtualBox or QEMU).
2. Install Windows inside it.
3. Install MTG inside the VM.
4. Use the VM only to generate the database, then copy the output to your Arch Linux system.

## Step 2.4 - Generate the Model Target database

1. Open the MTG.
2. Click Create New Model Target.
3. Import your 3D model (.obj or .fbx).
4. Check the Model Units setting. Make sure it is set to Meters and the dimensions match the real object.
5. Set up the Guide View: rotate the virtual camera to the angle from which a user would hold their phone.
6. Click Generate.
7. The MTG will create a .unitypackage file. Save it on your desktop.

## Step 2.5 - Import the database into Unity

1. In the Unity Editor, go to the Project window.
2. Drag the .unitypackage file from your desktop into the Project window.
3. A import window will appear. Click Import.
4. You will now see a new folder in your Project window containing the database.

## Step 2.6 - Create the Model Target GameObject in the scene

1. In the Hierarchy, make sure you are in the Location - 1.unity scene.
2. Go to the top menu: GameObject -> V,target Engine -> Model Target.
3. A new GameObject called ModelTarget will appear in the Hierarchy.
4. Click it. In the Inspector, find the Model Target Behaviour component.
5. In the Database field, use the dropdown to select the database you just imported.
6. Check the Physical Length, Physical Width, and Physical Height fields. They must match the real object in meters.

## Step 2.7 - Repeat for all models

Repeat steps 2.4 to 2.6 for every 3D model your friend created. Each model gets its own Model Target GameObject.

---

End of Phase 02. Your models are now trackable. Move to Phase 03.