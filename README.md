## Comp3000‑MLAgents‑Optimisation
ML‑Agent Movement Optimisation Across Multi‑Scenario Environments
Final Year BSc Computer Science Project – University of Plymouth
Author: Thomas Drew
    
# Table of contents
1. Project Overview
2. Requirments
3. Installation Guide
    2.1 Unity
    2.2 Simulation Environment and ML-agents
4. Running Environments
    3.1 Tag
    3.2 Race Track
    3.3 Maze
5. Trouble shooting
6. License 
7. Official Installation Guide

# Project Overview
This repository contains a Unity ML‑Agents project exploring how reinforcement learning agents optimise movement across environments with different reward densities, task structures, and behavioural requirements.

The project includes three custom environments:
    Tag (pursuit – dense rewards)
    Race Track (navigation – medium rewards with curriculum learning)
    Maze (exploration – sparse rewards)

All agents have the same training algorithm in PPO or Proximal Policy Optimisation and the same raycast observation system to allow for fair cross-comparisson.

# Requirements
Unity game engine: editor version 6000.3.8f1
Python 3.6
Anaconda Simulation environment
Unity MLagents

# Installation Guide
    Unity:
    Download Link: https://cloud.unity.com/home/organizations/5772582957023/onboarding/post-download?locale=en&code=sNFO3CGFtFc1epky2lnriQ005f&locale=en&session_state=47c09bc76ab12cabbc2a38663cf13a057fbe422244dee793b05de624b60db1e2.zE9b_e5sAGpoG2ENBjp8HA00af 

    Sign in with desired option

    Click Unity download link
    Select desired download location
    Upon download completion - Open Unity Hub
    In the Top Right of the Unity Hub select add -- Add project from disc
    Then select the "Main" folder from the github repository location
    If the project asks to open in "safe Mode" select Ignore 

    Located at the bottom of the screen will be an asset folder - Select scenes - Then your desired Environment folder (Tag, Race Track or Maze)

    Anaconda and MLagents:
    Anaconda Download Link: https://www.anaconda.com/download#windows
    
    Run the installer and use the default installation options
    After installation, open Anaconda Navigator once to complete setup, then close it

    Creating ML-agents environment in anaconda:
    Open Anaconda Prompt window
    Paste "conda create -n ml-agents python=3.6"
    When asked press y
    To activate the environment type "conda activate ml-agents

    Installing MLagents:
    With ml-agents environment active type "pip install mlagents"
    Once installed verify with "mlagents-learn --help"
    if more text appears you are good to move on

For any installation issues follow official link at the bottom of the readme

# Running Environments
## Tag
    Scenes/Tag/PredatorPrey #environment

    In Anaconda Promt window --
    mlagents-learn config/mlagents.yaml --run-id="#PlaceHolder"
    "#PlaceHolder" must be replaced whenever running a new training session - alternatives like "TagTest#1" or "TrainingSession1" 
    If you want to resume a Session add "--resume" to the end of the Command line

    Then once anaconda simulated environment is online
    Press play in Unity Engine

## Race Track
    Scenes/Race Track/raceTrack(LeftTurns) #environment

    In Anaconda Promt window --
    mlagents-learn config/mlagents.yaml --run-id="#PlaceHolder"
    "#PlaceHolder" must be replaced whenever running a new training session - alternatives like "TagTest#1" or "TrainingSession1" 
    If you want to resume a Session add "--resume" to the end of the Command line

    Then once anaconda simulated environment is online
    Press play in Unity Engine

    To perform Curriculum training Run raceTrack(LeftTurns) -- raceTrack(RightTurns) -- ComplexRaceTrack

## Maze
    Scenes/Maze/Stage 1 #environment

    In Anaconda Promt window --
    mlagents-learn config/mlagents.yaml --run-id="#PlaceHolder"
    "#PlaceHolder" must be replaced whenever running a new training session - alternatives like "TagTest#1" or "TrainingSession1" 
    If you want to resume a Session add "--resume" to the end of the Command line

    Then once anaconda simulated environment is online
    Press play in Unity Engine

    To perform Curriculum training Run Stage 1 -- Stage 2 -- Stage 3 -- Stage 4 -- Stage 5

# Trouble Shooting 
If an error is returned when attempting to run a test cycle ensure that the id is not repeated 
and if you want to repeat it add "--resume" or "--force"


# License 
This project is released for academic and educational purposes.
Unity ML‑Agents is licensed under Apache 2.0.

# Official Installation Guides
Installation guide ML-agents and Anaconda https://github.com/miyamotok0105/unity-ml-agents/blob/master/docs/Installation-Windows.md

