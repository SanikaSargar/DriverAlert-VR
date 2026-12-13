# DriverAlert VR

## VR-Based Real-Time Predictive Driver Alert System for Ghat Roads Using Multi-Modal Safety Visualization

DriverAlert VR is an academic virtual reality driving
simulator designed to demonstrate predictive driver
assistance and safety visualization on mountainous
and curved roads.

## Key Features

- Immersive ghat road driving environment
- Real-time predictive collision detection
- Time-to-Collision (TTC) estimation
- Four-level colour-coded risk visualization
- Overspeed detection
- Lane departure and wrong-lane warnings
- Voice, audio and controller haptic alert support
- Simulated emergency SOS system
- Continuous driving circuit
- Right-hand-drive vehicle cockpit
- Baseline and assisted driving modes
- Reaction time measurement
- Predicted near-miss measurement
- Driving telemetry and CSV export
- Session performance summary

## Technology Stack

| Component | Technology |
|---|---|
| Game Engine | Unity 6000.6.12f1 |
| Programming Language | C# |
| VR Framework | OpenXR |
| Target Headset | Meta Quest 2 |
| Physics | Unity Rigidbody |
| User Interface | TextMesh Pro |
| Data Storage | CSV |
| Target Platform | Android ARM64 |
| Scripting Backend | IL2CPP |
| Version Control | Git and GitHub |

## Running the Project

1. Clone this repository.
2. Open the project using Unity Hub.
3. Use Unity Editor 6000.6.12f1.
4. Allow Unity to import the required packages.
5. Open Assets/DriverAlert/Scenes/GhatRoad.unity.
6. Enter Play Mode.

## Desktop Controls

| Key | Function |
|---|---|
| W | Accelerate |
| S | Brake |
| A / D | Steering |
| R | Reset session |
| T | Switch baseline / assisted mode |
| F1-F5 | Select scenario |
| C | Cancel SOS |
| F6 | Manual SOS demonstration |
| F7 | Save session and display results |

## Risk Classification

- Green: Safe driving conditions
- Yellow: Caution
- Orange: High risk
- Red: Critical risk

## Project Status

- Core implementation: Completed
- Desktop functional testing: Completed
- Android APK build: Successful
- APK archive integrity verification: Completed
- Physical Meta Quest 2 testing: Pending
- Controlled experimental validation: Pending

## Academic Details

Nitte Meenakshi Institute of Technology, Bengaluru

Department of Information Science and Engineering

Major Project Phase-2

Academic Year: 2026-2027

### Project Team

| Student | USN |
|---|---|
| Samyukta Sudhir | 1NT23IS191 |
| Sargar Sanika Uttam | 1NT23IS196 |
| Thanushree Arun | 1NT23IS237 |
| Tejaswini Reddy U | 1NT23IS239 |

### Project Guide

Mrs. Lakshmi M, Assistant Professor

### Head of Department

Dr. Lakshmana

## Acknowledgements

Initial simulator reference:
https://github.com/lakshya-02/the_car_simulator_-vr-

The project was subsequently adapted and extended
to implement the DriverAlert VR safety system.

Third-party components remain subject to their
respective licences.

## Disclaimer

This project is an academic research prototype.
It is not a certified automotive safety system.

Emergency dispatch is simulated. Near-miss measurements
are prediction-based proxies. Physical headset performance
and real-world safety effectiveness are not yet validated.
