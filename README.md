# ShapeVR

I built ShapeVR for the Unity VR Developer internship assignment. The puzzle takes place at a table with three shapes: a cube, a sphere, and a cylinder. The goal is to place each shape on its matching pad to open the door.

## How to play

Pick up a shape and release it over the matching pad. A correct placement turns the pad green and locks the shape in place. If you pick the wrong pad, a message appears and the shape returns to its starting spot. You can also throw a shape off the table and it will come back.

The dashboard shows the time and how many shapes are left. **Reset** puts everything back and keeps the timer running. **Restart** starts a fresh attempt at zero. You can also use either option from the left wrist menu.

## Open the project

1. In Unity Hub, install **Unity 6000.2.2f1** with Android Build Support, Android SDK & NDK Tools, and OpenJDK.
2. Clone this repository or download and extract the ZIP.
3. In Unity Hub, click **Add** and select the folder that contains `Assets`, `Packages`, and `ProjectSettings`.
4. Open the project and let Unity restore the packages, including the Meta XR All-in-One SDK. Then open `Assets/Scenes/SampleScene.unity`.

## Build the APK

1. Open **File > Build Profiles** and select **Meta Quest** as the active profile.
2. Open **Scene List** and check that `SampleScene` is included.
3. Click **Build** and save the file as `ShapeVR.apk`.

## Testing

I used Meta XR Simulator on my Windows laptop to test the puzzle. I didn't have a Quest headset for this assignment, so I couldn't verify controller vibration or the 72 FPS target on the device.
