# Comp3000-Mlagents-Optimisation
# Table of contents
1. Requirments
2. Installation Guide
    2.1 Unity
    2.2 Simulation Environment
    2.3 ML-agents
3. Running Environments
    3.1 Tag
    3.2 Race Track
    3.3 Maze

# Requirements
Unity game engine: editor version 6000.3.8f1
Anaconda Simulation environment
Unity MLagents

# Installation Guide
    Unity:
    Downlaod Link: https://cloud.unity.com/home/organizations/5772582957023/onboarding/post-download?locale=en&code=sNFO3CGFtFc1epky2lnriQ005f&locale=en&session_state=47c09bc76ab12cabbc2a38663cf13a057fbe422244dee793b05de624b60db1e2.zE9b_e5sAGpoG2ENBjp8HA00af 

    Sign in with desired option

    Click Unity download link
    Select desired download location
    Upon download completion - Open Unity Hub
    In the Top Right of the Unity Hub select add -- Add project from disc
    Then select the "Main" folder from the github repository location
    If the project asks to open in "safe Mode" select Ignore 

    Located at the bottom of the screen will be an asset folder - Select scenes - Then your desired Environment folder (Tag, Race Track or Maze)

    Anaconda and MLagents:
    Installation guide https://github.com/miyamotok0105/unity-ml-agents/blob/master/docs/Installation-Windows.md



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



