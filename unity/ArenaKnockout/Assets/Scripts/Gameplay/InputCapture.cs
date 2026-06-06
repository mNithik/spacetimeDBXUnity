using ArenaKnockout.Data;
using ArenaKnockout.Networking;
using UnityEngine;

namespace ArenaKnockout.Gameplay;

public sealed class InputCapture : MonoBehaviour
{
    [SerializeField] private SpacetimeGameManager network;

    private uint _localFrame;
    private uint _lastSentFrame;
    private uint _predictedFrame;

    public uint LocalFrame => _localFrame;
    public uint InputMask { get; private set; }

    private void Awake()
    {
        network ??= SpacetimeGameManager.Instance;
    }

    private void Update()
    {
        if (network == null || !network.IsConnected)
        {
            return;
        }

        InputMask = ReadInputMask();
        _localFrame++;

        var sendFrame = _localFrame + (uint)ClientConstants.InputDelayFrames;
        if (sendFrame != _lastSentFrame)
        {
            network.SubmitInput(sendFrame, InputMask);
            _lastSentFrame = sendFrame;
        }
    }

    public uint ReadInputMask()
    {
        uint mask = 0;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) mask |= ClientConstants.InputLeft;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) mask |= ClientConstants.InputRight;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) mask |= ClientConstants.InputUp;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) mask |= ClientConstants.InputDown;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.K)) mask |= ClientConstants.InputJump;
        if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Return)) mask |= ClientConstants.InputAttack;
        if (Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.LeftShift)) mask |= ClientConstants.InputSpecial;
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) mask |= ClientConstants.InputShield;
        return mask;
    }
}
