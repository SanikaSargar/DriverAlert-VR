using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace DriverAlert {
public static class DemoInput {
 public static bool Press(KeyCode k) {
 bool v=false;
#if ENABLE_LEGACY_INPUT_MANAGER
 v=Input.GetKeyDown(k);
#endif
#if ENABLE_INPUT_SYSTEM
 if(Keyboard.current!=null && System.Enum.TryParse<Key>(k.ToString(),true,out var key)) v|=Keyboard.current[key].wasPressedThisFrame;
#endif
 return v;
 }
 public static Vector2 Drive() { Vector2 v=Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
 v=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
#endif
#if ENABLE_INPUT_SYSTEM
 var k=Keyboard.current; if(k!=null) v+=new Vector2((k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0),(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0));
 if(Gamepad.current!=null) v+=new Vector2(Gamepad.current.leftStick.x.ReadValue(),Gamepad.current.rightTrigger.ReadValue()-Gamepad.current.leftTrigger.ReadValue());
#endif
 return Vector2.ClampMagnitude(v+QuestInput.Drive(),1); }
}}
