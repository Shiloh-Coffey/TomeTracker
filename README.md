# Tome Tracker

A Dalamud plugin for Final Fantasy XIV that tracks your crafting and gathering tome progress.

## Overview

Tome Tracker automatically loads all available tomes from the game data and shows you which ones are unlocked for each crafting and gathering class. It uses direct game state access for accurate, real-time information.

## Features

- **Automatic Tome Loading** - Loads tomes directly from FFXIV's game data
- **Real-time Status** - Shows unlocked/locked status using game state
- **Class-based Filtering** - View tomes specific to each crafting or gathering class
- **Direct Game Access** - Uses the same approach as CollectorsAnxiety for accuracy
- **Auto-loading** - Tomes load automatically when you open the window

## Usage

- **Command**: `/tometracker` - Opens the main window
- **Main UI**: Accessible through Dalamud's plugin interface
- **Auto-loading**: Tomes load automatically on first open

## File Structure

```
TomeTracker/
├── Plugin.cs                 # Main plugin class
├── Services/
│   └── PlayerDataService.cs # Core tome data service
├── Windows/
│   └── TomeTrackerWindow.cs # Main UI window
└── TomeTracker.csproj       # Project configuration
```