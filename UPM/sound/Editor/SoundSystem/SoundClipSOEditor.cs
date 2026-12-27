using _TevLib.SoundSystem.Runtime;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace _TevLib.SoundSystem.Editor
{
    [NoAutoStaticsCleanup]
    [CustomEditor(typeof(SoundClipSO))]
    public class SoundClipSOEditor : UnityEditor.Editor
    {
        [SerializeField] private VisualTreeAsset editorView;

        private const int WaveformHeight = 80;
        private const float MinDuration = 0.1f;
        private const float HandleGrabW = 15f; 
        
        private Texture _waveformTexture;
        private AudioClip _cachedClip;
        private bool _draggingStart;
        private bool _draggingEnd;
        private int _dragControlId;
        private float _dragOffset;
        private bool _updatingRange;
        private bool _isPlaying;
        private float _playEndClipTime;

        private enum RangeBoundary { Both, Start, End }

        private Label _startLabel;
        private Label _endLabel;
        private Button _playBtn;
        private VisualElement _controlContainer;
        private IMGUIContainer _waveformContainer;

        /// <summary>
        /// 이거 2개는 에디터 전용이다. 씬에 저장되지 않고 보이지 않는다.
        /// </summary>
        private static GameObject _previewGO;
        private static AudioSource _previewSource;

        private void OnEnable()
        {
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            StopPreview();
            _isPlaying = false;
            if(_waveformTexture != null)
                DestroyImmediate(_waveformTexture);
        }

        public override VisualElement CreateInspectorGUI()
        {
            SoundClipSO so = target as SoundClipSO;

            if (editorView == null)
            {
                Debug.LogError("[SoundClipSOEditor] editorView is null.");
                return base.CreateInspectorGUI(); //기본 인스펙터로 폴백해라.
            }
            
            VisualElement root = new VisualElement();
            editorView.CloneTree(root); //중요!!!!!
            _cachedClip = so.clip;
            NormalizeRange(so, RangeBoundary.Both);

            _startLabel = root.Q<Label>("start-label");
            _endLabel = root.Q<Label>("end-label");
            _playBtn = root.Q<Button>("play-btn");
            _controlContainer = root.Q<VisualElement>("control-container");
            
            //웨이브 폼 그려주는 부분 여기서
            _waveformContainer = new IMGUIContainer(() => OnWaveformGUI(so));
            _waveformContainer.style.height = WaveformHeight;
            root.Q<VisualElement>("waveform-slot").Add(_waveformContainer);
            
            
            //클립을 사용자가 넣었을 때 감지하는 로직도 만들어야겠지
            root.Q<PropertyField>("clip-field")
                .RegisterValueChangeCallback(evt => OnClipFieldChange(so, evt));

            root.Q<PropertyField>("start-time-field")
                .RegisterValueChangeCallback(evt => OnRangeFieldChange(so, RangeBoundary.Start));
            root.Q<PropertyField>("end-time-field")
                .RegisterValueChangeCallback(evt => OnRangeFieldChange(so, RangeBoundary.End));

            _playBtn.clicked += () => OnPlayBtnClicked(so);
            
            //초기화
            bool hasClip = so.clip != null;
            _controlContainer.style.display = hasClip ? DisplayStyle.Flex : DisplayStyle.None;

            if (hasClip)
                UpdateLabels(so);
            
            return root;
        }

        private void OnClipFieldChange(SoundClipSO so, SerializedPropertyChangeEvent evt)
        {
            AudioClip newClip = evt.changedProperty.objectReferenceValue as AudioClip;

            if (newClip == _cachedClip) return;
            
            _cachedClip = newClip;
            ResetPreview();

            if (_waveformTexture != null)
            {
                DestroyImmediate(_waveformTexture);
                _waveformTexture = null;
            }

            if (newClip != null)
            {
                //클립이 교체된거니까 start와 endtime을 초기화해줘야 한다.
                SetRange(0f, newClip.length);
            }
            
            _controlContainer.style.display = newClip != null 
                ? DisplayStyle.Flex : DisplayStyle.None;
            
            UpdateLabels(so);
            _waveformContainer?.MarkDirtyRepaint(); //웨이브폼이 그려져있는걸 더럽다고 마킹해서 다시 그리게
        }
        
        private void OnRangeFieldChange(SoundClipSO so, RangeBoundary boundary)
        {
            if (_updatingRange || so == null || so.clip == null || so.clip != _cachedClip)
                return;

            NormalizeRange(so, boundary);
            ResetPreview();
            UpdateLabels(so);
            _waveformContainer?.MarkDirtyRepaint();
        }

        private void NormalizeRange(SoundClipSO so, RangeBoundary boundary)
        {
            if (so == null || so.clip == null) return;

            float duration = so.clip.length;
            float minimum = Mathf.Min(MinDuration, duration);
            float start = float.IsNaN(so.startTime) ? 0f : so.startTime;
            float end = float.IsNaN(so.endTime) ? duration : so.endTime;

            if (boundary == RangeBoundary.Start)
            {
                end = Mathf.Clamp(end, minimum, duration);
                start = Mathf.Clamp(start, 0f, Mathf.Max(0f, end - minimum));
            }
            else
            {
                if (boundary == RangeBoundary.Both && start == 0f && end == 0f)
                    end = duration;

                start = Mathf.Clamp(start, 0f, Mathf.Max(0f, duration - minimum));
                end = Mathf.Clamp(end, Mathf.Min(duration, start + minimum), duration);
            }

            SetRange(start, end);
        }

        private void SetRange(float start, float end)
        {
            if (_updatingRange) return;

            _updatingRange = true;
            try
            {
                serializedObject.Update();
                SerializedProperty startProperty = serializedObject.FindProperty("startTime");
                SerializedProperty endProperty = serializedObject.FindProperty("endTime");

                if (startProperty.floatValue == start && endProperty.floatValue == end)
                    return;

                startProperty.floatValue = start;
                endProperty.floatValue = end;
                serializedObject.ApplyModifiedProperties();
            }
            finally
            {
                _updatingRange = false;
            }
        }

        private void ResetPreview()
        {
            if (!_isPlaying) return;
            StopPreview();
            _isPlaying = false;
            if (_playBtn != null) _playBtn.text = "▶ Play";
        }

        private void UpdateLabels(SoundClipSO so)
        {
            if (so == null) return;
            if (_startLabel != null) _startLabel.text = $"Start: {so.startTime:F3}s";
            if (_endLabel != null) _endLabel.text = $"End : {so.endTime:F3}s";
        }

        private void OnWaveformGUI(SoundClipSO so)
        {
            if (so == null || so.clip == null || so.clip.length <= 0f) return;

            Rect wRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                GUILayout.Height(WaveformHeight), GUILayout.ExpandWidth(true));

            if (Event.current.type == EventType.Repaint)
            {
                int w = Mathf.Max(1, (int)wRect.width);

                if (_waveformTexture == null || _waveformTexture.width != w)
                    _waveformTexture = BuildWaveform(so.clip, w, WaveformHeight);
            }
            
            if(_waveformTexture != null)
                DrawWaveformAndHandles(wRect, so);
            
            //드래그가 이루어지고 난뒤에 다시 라벨 갱신
            if(Event.current.type == EventType.Repaint)
                UpdateLabels(so);
        }

        private Texture BuildWaveform(AudioClip clip, int width, int height)
        {
            float[] samples = new float[clip.samples * clip.channels];
            clip.GetData(samples, 0);

            int total = clip.samples;
            int chans = clip.channels;
            
            Color bgColor = new Color(0.13f, 0.13f, 0.13f, 1f);
            Color waveColor = new Color(0.38f, 0.68f, 1f, 1f);
            Color[] pixels = new Color[width * height];
            
            for(int i = 0; i < pixels.Length; i++)
                pixels[i] = bgColor; //배경색으로 칠해버린다.
            
            //텍스처의 각 픽셀을 열단위로 순회한다. ( 한 열이 오디오 샘플 구간 하나에 대응한다.)
            for (int x = 0; x < width; x++)
            {
                int s0 = (int)((float)x / width * total) * chans;
                int s1 = (int)((float)(x + 1) / width * total) * chans;
                
                s1 = Mathf.Min(s1, samples.Length); //배열 범위를 초과하지 않도록 한다.
                //해당 구간 폭이 0이면 최소 샘플 한개는 읽도록 한다.
                if (s0 >= s1) s1 = s0 + 1;

                //해당 구간에서 최소값과 최대값을 탐색하여 기록한다.
                float lo = 0f, hi = 0f;
                for (int s = s0; s < s1; s++)
                {
                    if(samples[s] < lo) lo = samples[s];
                    if(samples[s] > hi) hi = samples[s];
                }
                
                //샘플링된 값을 -1~ +1을 픽셀좌표 (0~height)로 변환해서 그려준다.
                int yLo = Mathf.Clamp((int)((lo * 0.5f + 0.5f) * height), 0, height - 1);
                int yHi = Mathf.Clamp((int)((hi * 0.5f + 0.5f) * height), 0, height - 1);
                
                for(int y = yLo; y <= yHi; y++)
                    pixels[y * width + x] = waveColor;
            }
            
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            return tex; 
        }

        private void DrawWaveformAndHandles(Rect wRect, SoundClipSO so)
        {
            float duration = so.clip.length;
            float startX = wRect.x + Mathf.Clamp01(so.startTime / duration) * wRect.width;
            float endX = wRect.x + Mathf.Clamp01(so.endTime / duration) * wRect.width;
            
            GUI.DrawTexture(wRect, _waveformTexture, ScaleMode.StretchToFill);

            Color outColor = new Color(0, 0, 0, 0.5f);
            EditorGUI.DrawRect(new Rect(wRect.x, wRect.y, startX - wRect.x, wRect.height), outColor);
            EditorGUI.DrawRect(new Rect(endX, wRect.y, wRect.xMax - endX, wRect.height), outColor);
            
            //재생해주는 재생바 헤드
            if (_isPlaying && _previewSource != null && _previewSource.clip == so.clip)
            {
                float headX = wRect.x + (_previewSource.time/ duration) * wRect.width;
                EditorGUI.DrawRect(new Rect(headX - 1, wRect.y, 2, wRect.height), Color.white);
            }
            
            EditorGUI.DrawRect(new Rect(startX - 1, wRect.y, 2, wRect.height), 
                new Color(0.25f, 0.9f, 0.25f));
            EditorGUI.DrawRect(new Rect(startX - 5, wRect.y, 10, 12), 
                new Color(0.25f, 0.9f, 0.25f));
            EditorGUI.DrawRect(new Rect(endX - 1, wRect.y, 2, wRect.height), 
                new Color(0.95f, 0.35f, 0.2f));
            EditorGUI.DrawRect(new Rect(endX - 5, wRect.y, 10, 12), 
                new Color(0.95f, 0.35f, 0.2f));
            
            Rect startGrab = new Rect(startX - HandleGrabW * 0.5f, wRect.y, HandleGrabW, wRect.height);
            Rect endGrab = new Rect(endX - HandleGrabW * 0.5f, wRect.y, HandleGrabW, wRect.height);
            
            EditorGUIUtility.AddCursorRect(startGrab, MouseCursor.ResizeHorizontal);
            EditorGUIUtility.AddCursorRect(endGrab, MouseCursor.ResizeHorizontal);
            
            HandleDrag(wRect, so, startGrab, endGrab, duration);
        }

        private void HandleDrag(Rect rect, SoundClipSO so, Rect startGrab, Rect endGrab, float duration)
        {
            if (rect.width <= 0f || duration <= 0f) return;

            int controlId = GUIUtility.GetControlID(FocusType.Passive, rect);
            Event e = Event.current;
            switch (e.GetTypeForControl(controlId))
            {
                case EventType.MouseDown when e.button == 0 && GUIUtility.hotControl == 0:
                {
                    bool hitStart = startGrab.Contains(e.mousePosition);
                    bool hitEnd = endGrab.Contains(e.mousePosition);
                    if (!hitStart && !hitEnd) break;

                    // Select the nearest handle when their hit areas overlap.
                    float mouseX = e.mousePosition.x;
                    float startX = startGrab.center.x;
                    float endX = endGrab.center.x;
                    _draggingStart = hitStart && (!hitEnd ||
                        Mathf.Abs(mouseX - startX) < Mathf.Abs(mouseX - endX) ||
                        (Mathf.Approximately(Mathf.Abs(mouseX - startX), Mathf.Abs(mouseX - endX))
                            && mouseX <= (startX + endX) * 0.5f));
                    _draggingEnd = !_draggingStart;
                    _dragOffset = mouseX - (_draggingStart ? startX : endX);
                    _dragControlId = controlId;
                    GUIUtility.hotControl = controlId;
                    ResetPreview();
                    e.Use();
                    break;
                }
                case EventType.MouseDrag when GUIUtility.hotControl == controlId && _dragControlId == controlId:
                {
                    float t = Mathf.Clamp01((e.mousePosition.x - _dragOffset - rect.x) / rect.width) * duration;
                    float minimum = Mathf.Min(MinDuration, duration);

                    if (_draggingStart)
                    {
                        float end = Mathf.Clamp(so.endTime, minimum, duration);
                        SetRange(Mathf.Clamp(t, 0f, Mathf.Max(0f, end - minimum)), end);
                    }
                    else if (_draggingEnd)
                    {
                        float start = Mathf.Clamp(so.startTime, 0f, Mathf.Max(0f, duration - minimum));
                        SetRange(start, Mathf.Clamp(t, Mathf.Min(duration, start + minimum), duration));
                    }

                    UpdateLabels(so);
                    _waveformContainer?.MarkDirtyRepaint();
                    e.Use();
                    break;
                }
                case EventType.MouseUp when e.button == 0 && GUIUtility.hotControl == controlId && _dragControlId == controlId:
                {
                    GUIUtility.hotControl = 0;
                    _dragControlId = 0;
                    _draggingStart = _draggingEnd = false;
                    e.Use();
                    break;
                }
                case EventType.Ignore when _dragControlId == controlId:
                {
                    if (GUIUtility.hotControl == controlId) GUIUtility.hotControl = 0;
                    _dragControlId = 0;
                    _draggingStart = _draggingEnd = false;
                    break;
                }
            }
        }

        private void OnPlayBtnClicked(SoundClipSO so)
        {
            if (so == null || so.clip == null || so.clip.length <= 0f) return;
            //정지
            if (_isPlaying)
            {
                StopPreview();
                _isPlaying = false;
                _playBtn.text = "▷ Play";
            }
            else
            {
                NormalizeRange(so, RangeBoundary.Both);
                float pitch = so.pitch;
                if (so.randomizePitch)
                {
                    pitch = Mathf.Clamp(pitch + Random.Range(-so.randomPitchModifier, so.randomPitchModifier)
                                        ,0.1f, 3f);
                }
                _playEndClipTime = so.endTime;
                PlayPreview(so.clip, so.startTime, pitch , so.volume);
                _isPlaying = true;
                _playBtn.text = "□ Stop";
            }
        }

        private void PlayPreview(AudioClip clip, float startTime, float pitch , float volume)
        {
            AudioSource src = EnsurePreviewSource();
            src.clip = clip;
            src.pitch = pitch;
            src.volume = volume;
            src.timeSamples = Mathf.Clamp(Mathf.RoundToInt(startTime * clip.frequency), 0, Mathf.Max(0, clip.samples - 1));
            src.Play();
        }

        private void OnEditorUpdate()
        {
            if (!_isPlaying) return;

            bool srcStopped = _previewSource == null || !_previewSource.isPlaying;
            bool reachedEnd = _previewSource != null && _previewSource.time >= _playEndClipTime;

            if (srcStopped || reachedEnd)
            {
                StopPreview();
                _isPlaying = false;
                if (_playBtn != null)
                    _playBtn.text = "▷ Play";
            }
            
            _waveformContainer?.MarkDirtyRepaint();
        }

        private void StopPreview()
        {
            _previewSource?.Stop();
        }
        
        private static AudioSource EnsurePreviewSource()
        {
            if (_previewSource != null) return _previewSource;

            _previewGO = EditorUtility.CreateGameObjectWithHideFlags(
                "~SoundPreview", HideFlags.HideAndDontSave, typeof(AudioSource));
            _previewSource = _previewGO.GetComponent<AudioSource>();
            
            return _previewSource;
        }

    }
}
