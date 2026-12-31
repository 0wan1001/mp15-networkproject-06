using System;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Tab 키로 다음 입력칸, Shift+Tab으로 앞 입력칸에 간다. 끝에서는 반대쪽 끝으로 돈다. LoginPopup과 SignUpPopup이 쓴다.</summary>
public class InputTabMover
{
    private readonly InputField[] _inputs;

    /// <summary>입력칸은 넘어갈 순서대로 넣는다.</summary>
    public InputTabMover(params InputField[] inputs) => _inputs = inputs;

    /// <summary>팝업의 Update에서 부른다. 이 입력칸들 중 하나를 쓰고 있을 때만 움직인다.</summary>
    public void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.tabKey.wasPressedThisFrame) return;

        int index = Array.FindIndex(_inputs, input => input.gameObject == EventSystem.current.currentSelectedGameObject);
        // 처리 중에는 입력칸이 잠겨 있다.
        if (index < 0 || !_inputs[index].IsInteractable()) return;

        int step = keyboard.shiftKey.isPressed ? -1 : 1;
        _inputs[(index + step + _inputs.Length) % _inputs.Length].Select();
    }
}
