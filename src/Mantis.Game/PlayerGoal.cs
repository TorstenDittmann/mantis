using System.Numerics;

namespace Mantis.Game;

/// <summary>
/// What the player has to do now, exactly as the picture tells it. Return it from <see cref="Game.CurrentGoal"/>, draw the
/// line and the marker from it, and mantis playtest can send players through the game who know nothing else.
/// Never put in more than the picture shows, or the test players find a way that nobody else finds.
/// </summary>
/// <param name="Text">The line on the screen, such as "Light the lamps: 2 of 5". Count in it, so that progress shows.</param>
/// <param name="At">The place, if a marker, a light or a person shows it. Null if the player has to look for it.</param>
/// <param name="Press">The button, if the picture names one. The player presses it within <paramref name="Reach"/>, or anywhere without a place.</param>
/// <param name="Reach">How near the player goes, in the units of the game.</param>
public sealed record PlayerGoal(string Text, Vector3? At = null, PlayerButtons Press = PlayerButtons.None, float Reach = 1.5f);
