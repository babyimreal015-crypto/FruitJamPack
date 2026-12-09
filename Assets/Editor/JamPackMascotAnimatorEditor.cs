using UnityEditor;
using UnityEngine;
using FruitJam.JamPack;

namespace FruitJam.Editor
{
    [CustomEditor(typeof(JamPackMascotAnimator))]
    public class JamPackMascotAnimatorEditor : UnityEditor.Editor
    {
        private enum PreviewMode { None, Idle, Cheer }

        private PreviewMode currentMode = PreviewMode.None;
        private double previewStartTime;
        private JamPackMascotAnimator activeMascot;

        private void OnDisable()
        {
            StopPreview();
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var mascot = (JamPackMascotAnimator)target;

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Edit Mode Preview", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Preview Idle", GUILayout.Height(28)))
                {
                    if (Application.isPlaying)
                        StopPreview();
                    else
                        StartPreview(mascot, PreviewMode.Idle);
                }

                if (GUILayout.Button("Preview Cheer", GUILayout.Height(28)))
                {
                    if (Application.isPlaying)
                        mascot.PlayCheer();
                    else
                        StartPreview(mascot, PreviewMode.Cheer);
                }

                GUI.enabled = currentMode != PreviewMode.None;
                if (GUILayout.Button("Stop & Reset", GUILayout.Height(28)))
                {
                    StopPreview();
                }
                GUI.enabled = true;
            }
        }

        private void StartPreview(JamPackMascotAnimator mascot, PreviewMode mode)
        {
            StopPreview();
            activeMascot = mascot;
            currentMode = mode;
            previewStartTime = EditorApplication.timeSinceStartup;
            activeMascot.EditorBeginPreview();
            EditorApplication.update += OnEditorUpdate;
        }

        private void StopPreview()
        {
            EditorApplication.update -= OnEditorUpdate;
            if (activeMascot != null)
                activeMascot.EditorStopPreview();

            activeMascot = null;
            currentMode = PreviewMode.None;
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
        }

        private void OnEditorUpdate()
        {
            if (activeMascot == null || Application.isPlaying)
            {
                StopPreview();
                return;
            }

            float elapsed = (float)(EditorApplication.timeSinceStartup - previewStartTime);

            if (currentMode == PreviewMode.Idle)
            {
                activeMascot.EditorTickIdle(elapsed);
            }
            else if (currentMode == PreviewMode.Cheer)
            {
                activeMascot.EditorTickCheer(elapsed);
                if (elapsed >= activeMascot.CheerDuration)
                {
                    StopPreview();
                    return;
                }
            }

            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
    }
}
