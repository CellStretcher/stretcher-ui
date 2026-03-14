using Newtonsoft.Json.Schema;

namespace StretcherUI.Util;

/// <summary>
///     Contains the JSON schema definition for the Stretcher configuration.
/// </summary>
public static class JsonSchema
{
    /// <summary>
    ///   JSON schema for validating the Stretcher configuration.
    ///   Ensures that the configuration adheres to the defined structure and constraints.
    /// </summary>
    public static readonly JSchema StretcherConfigSchema = JSchema.Parse(
        """
        {
          "type": "object",
          "additionalProperties": false,
          "required": [
            "alwaysStretchBalanced",
            "defaultStepSize",
            "defaultSpeed",
            "defaultSpeedMs",
            "keybindMoveLeft",
            "keybindMoveRight",
            "keybindMoveForward",
            "keybindMoveBackward",
            "keybindStretch",
            "keybindContract",
            "keybindStop"
          ],
          "properties": {
            "alwaysStretchBalanced": {
              "type": "boolean"
            },
            "defaultStepSize": {
              "type": "integer",
              "minimum": 0
            },
            "defaultSpeed": {
              "type": "integer",
              "minimum": 0
            },
            "defaultSpeedMs": {
              "type": "integer",
              "minimum": 0
            },
            "keybindMoveLeft": {
              "type": "integer"
            },
            "keybindMoveRight": {
              "type": "integer"
            },
            "keybindMoveForward": {
              "type": "integer"
            },
            "keybindMoveBackward": {
              "type": "integer"
            },
            "keybindStretch": {
              "type": "integer"
            },
            "keybindContract": {
              "type": "integer"
            },
            "keybindStop": {
              "type": "integer"
            }
          }
        }
        """
    );
}