# A* Pathfinding System Setup Guide

## Overview
This pathfinding system provides A* pathfinding for Tigers and Chickens (Prey) in the TigerScene. Each node in the grid represents a 1x1 tile in world coordinates, making it easy to work with.

## Files Created
1. **Node.cs** - Represents a single grid cell with walkability and cost information
2. **Grid.cs** - Manages the grid and creates nodes based on terrain and obstacles
3. **Pathfinding.cs** - Implements the A* algorithm to find paths between positions
4. **Heap.cs** - Optimized priority queue for efficient pathfinding
5. **PathFollower.cs** - Helper component for entities to follow calculated paths

## Setup Instructions

### 1. Create the Grid GameObject
1. In your TigerScene, create a new Empty GameObject
2. Name it "PathfindingGrid"
3. Position it at the center of your terrain (usually at world origin 0,0,0)

### 2. Add Components to PathfindingGrid
1. Add the **Grid** component to PathfindingGrid
2. Add the **Pathfinding** component to PathfindingGrid

### 3. Configure the Grid Component
In the Grid component Inspector:
- **Unwalkable Mask**: Set this to include layers that contain obstacles
  - You may need to create a new layer called "Obstacle"
  - Assign trees and other obstacles to this layer
- **Grid World Size**: Set the size of your pathfinding area
  - Example: X = 100, Y = 100 for a 100x100 unit area
  - Adjust based on your terrain size
- **Node Radius**: Leave at 0.5 (creates 1x1 tiles)
- **Display Grid Gizmos**: Enable this to visualize the grid in Scene view
  - White cubes = walkable nodes
  - Red cubes = unwalkable nodes (obstacles)

### 4. Set Up Obstacle Layers
1. Go to Edit > Project Settings > Tags and Layers
2. Create a new layer called "Obstacle" (or use an existing one)
3. Assign your tree GameObjects to this layer
4. In the Grid component, set the "Unwalkable Mask" to include the "Obstacle" layer

### 5. Tiger and Prey Integration
The pathfinding has already been integrated into Tiger.cs and Prey.cs:
- Both scripts now automatically add a PathFollower component
- They use pathfinding when:
  - **Tigers**: Hunting, chasing prey, seeking mates
  - **Chickens**: Seeking food, seeking mates
- If pathfinding fails, they fall back to direct movement

### 6. Adjustable Parameters
In the Inspector for Tigers and Prey, you'll find a new "Pathfinding" section:
- **Path Update Rate**: How often to recalculate the path (default: 1 second)
  - Lower = more responsive but more CPU intensive
  - Higher = less responsive but better performance

## How It Works

### Grid System
- The grid divides your terrain into 1x1 world unit tiles
- Each tile is checked for obstacles using Physics.CheckSphere
- Tiles with obstacles are marked as unwalkable

### Pathfinding
- When an entity needs to move to a target, it requests a path
- The A* algorithm finds the optimal path avoiding obstacles
- The path is simplified to only include turning points
- The entity follows waypoints along the path

### Dynamic Obstacle Detection
- The grid is created at startup based on existing obstacles
- To update the grid during gameplay (for dynamic obstacles), call:
  ```csharp
  Grid.instance.UpdateGrid();
  ```

## Debugging

### Visualizing Paths
- Paths are shown as green cubes in Scene view when an entity has an active path
- Green lines connect the waypoints

### Visualizing the Grid
- Enable "Display Grid Gizmos" on the Grid component
- White = walkable, Red = obstacle

### Common Issues
1. **Entities not avoiding obstacles**:
   - Check that obstacles are on the correct layer
   - Verify the Unwalkable Mask includes the obstacle layer
   - Make sure Node Radius is set correctly (0.5 for 1x1 tiles)

2. **Path not found**:
   - Target might be in an unwalkable area
   - Grid might be too small
   - Check console for errors

3. **Performance issues**:
   - Increase Path Update Rate (less frequent updates)
   - Reduce Grid World Size if possible
   - Ensure grid isn't recreating every frame

## Performance Optimization
- The pathfinding runs as a coroutine to avoid frame drops
- Paths are cached and only recalculated periodically
- The Heap data structure ensures efficient node sorting

## Future Enhancements
- Dynamic obstacle avoidance (updating grid during runtime)
- Different movement costs for different terrain types
- Path smoothing for more natural movement
- Obstacle avoidance for wandering behavior
