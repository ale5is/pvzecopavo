using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class EmptyAnimatorDefaultStateMigration
{
    private sealed class ControllerExpectation
    {
        public string ControllerPath;
        public bool RequiresDefaultTransition;
        public string CallerPath;
        public string[] CallTokens;
        public string[] CalledStates;
    }

    private static readonly ControllerExpectation[] ExpectedControllers =
    {
        new ControllerExpectation { ControllerPath = "Assets/AnimatorController/BackYardLeaf.controller", RequiresDefaultTransition = true },
        new ControllerExpectation { ControllerPath = "Assets/AnimatorController/Cage_Controller.controller", CallerPath = "Scripts/01_Gameplay/CombatEffects/Cage.cs", CallTokens = new[] { ".Play(\"CageSplit\")" }, CalledStates = new[] { "CageSplit" } },
        new ControllerExpectation { ControllerPath = "Assets/AnimatorController/FrontYardLeaf.controller", RequiresDefaultTransition = true },
        new ControllerExpectation { ControllerPath = "Assets/AnimatorController/ScaredyShroom_Controller.controller", CallerPath = "Scripts/01_Gameplay/Plants/ScaredyShroom.cs", CallTokens = new[] { "PlayAnim(\"anim_blink\", 1)" }, CalledStates = new[] { "anim_blink" } },
        new ControllerExpectation { ControllerPath = "Assets/AnimatorController/SlotMachine_Controller.controller", CallerPath = "Scripts/05_UI/SlotMachine.cs", CallTokens = new[] { "SlotAnimator.Play(\"down\")", "SlotAnimator.Play(\"up\")" }, CalledStates = new[] { "down", "up" } },
        new ControllerExpectation { ControllerPath = "Assets/AnimatorController/Squash_Controller.controller", CallerPath = "Scripts/01_Gameplay/Plants/Squash.cs", CallTokens = new[] { "PlayAnim(\"anim_blink\", 1)" }, CalledStates = new[] { "anim_blink" } }
    };

    public static void ValidateCurrentProject()
    {
        List<string> emptyDefaultStates = new List<string>();
        foreach (ControllerExpectation expectation in ExpectedControllers)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(expectation.ControllerPath);
            if (controller == null)
                throw new InvalidOperationException("Expected animator controller is missing: " + expectation.ControllerPath);

            int emptyCount = 0;
            int motionCount = 0;
            bool emptyDefaultHasTransition = false;
            HashSet<string> clipBackedStates = new HashSet<string>(StringComparer.Ordinal);
            AnimatorControllerLayer[] layers = controller.layers;
            for (int i = 0; i < layers.Length; i++)
                ValidateStateMachine(layers[i].stateMachine, expectation.ControllerPath + "/" + layers[i].name, emptyDefaultStates, clipBackedStates, ref emptyCount, ref motionCount, ref emptyDefaultHasTransition);

            if (emptyCount != 1)
                throw new InvalidOperationException(expectation.ControllerPath + " must contain exactly one empty default state; found " + emptyCount + ".");
            if (motionCount == 0)
                throw new InvalidOperationException(expectation.ControllerPath + " has no non-empty animation motions.");

            if (expectation.RequiresDefaultTransition)
            {
                if (!emptyDefaultHasTransition)
                    throw new InvalidOperationException(expectation.ControllerPath + " requires outgoing transitions from its empty default state.");
            }
            else
            {
                string callerPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, expectation.CallerPath));
                if (!System.IO.File.Exists(callerPath))
                    throw new InvalidOperationException("Animator state caller source is missing: " + expectation.CallerPath);
                string caller = System.IO.File.ReadAllText(callerPath);
                for (int i = 0; i < expectation.CallTokens.Length; i++)
                    if (!caller.Contains(expectation.CallTokens[i]))
                        throw new InvalidOperationException(expectation.ControllerPath + " is missing its direct state call: " + expectation.CallTokens[i]);
                for (int i = 0; i < expectation.CalledStates.Length; i++)
                    if (!clipBackedStates.Contains(expectation.CalledStates[i]))
                        throw new InvalidOperationException(expectation.ControllerPath + " does not retain the clip-backed state " + expectation.CalledStates[i] + ".");
            }
        }

        if (emptyDefaultStates.Count != ExpectedControllers.Length)
            throw new InvalidOperationException("Expected six intentional empty default states; found " + emptyDefaultStates.Count + ".");

        Debug.Log("[EmptyAnimatorDefaultStateMigration] PASS: six empty New State nodes are default idle/entry states; two have authored outgoing transitions and four are retained by explicit script-driven animation calls. " + string.Join("; ", emptyDefaultStates.ToArray()));
    }

    private static void ValidateStateMachine(
        AnimatorStateMachine machine,
        string path,
        List<string> emptyDefaultStates,
        HashSet<string> clipBackedStates,
        ref int emptyCount,
        ref int motionCount,
        ref bool emptyDefaultHasTransition)
    {
        if (machine == null)
            throw new InvalidOperationException("Animator state machine is missing: " + path);

        ChildAnimatorState[] states = machine.states;
        for (int i = 0; i < states.Length; i++)
        {
            AnimatorState state = states[i].state;
            if (state == null)
                throw new InvalidOperationException("Animator state is null: " + path);

            if (state.motion == null)
            {
                if (machine.defaultState != state || state.name != "New State")
                    throw new InvalidOperationException("An empty animator state is not a default New State: " + path + "/" + state.name);

                emptyCount++;
                emptyDefaultStates.Add(path + "/" + state.name);
                if (state.transitions != null && state.transitions.Length > 0)
                    emptyDefaultHasTransition = true;
            }
            else
            {
                motionCount++;
                clipBackedStates.Add(state.name);
            }
        }

        ChildAnimatorStateMachine[] children = machine.stateMachines;
        for (int i = 0; i < children.Length; i++)
            ValidateStateMachine(children[i].stateMachine, path + "/" + children[i].stateMachine.name, emptyDefaultStates, clipBackedStates, ref emptyCount, ref motionCount, ref emptyDefaultHasTransition);
    }
}
