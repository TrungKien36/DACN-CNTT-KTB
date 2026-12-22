'use strict';

// ---------------------------------------------------------
// 0. Password Visibility Toggle (Show / Hide Eye Button)
// ---------------------------------------------------------
(function initPasswordToggles() {
    const EYE_OPEN_SVG = '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"/><circle cx="12" cy="12" r="3"/></svg>';
    const EYE_CLOSED_SVG = '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94"/><path d="M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19"/><line x1="1" y1="1" x2="23" y2="23"/></svg>';

    document.querySelectorAll('input[type="password"]').forEach((input) => {
        if (!input.parentNode || input.parentElement?.classList.contains('password-field-wrap')) {
            return;
        }

        const wrap = document.createElement('div');
        wrap.className = 'password-field-wrap';
        input.parentNode.insertBefore(wrap, input);
        wrap.appendChild(input);

        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'password-toggle-btn';
        btn.setAttribute('aria-label', 'Hiện mật khẩu');
        btn.setAttribute('aria-pressed', 'false');
        btn.title = 'Hiện mật khẩu';
        btn.innerHTML = EYE_OPEN_SVG;

        btn.addEventListener('click', () => {
            const isHidden = input.type === 'password';
            input.type = isHidden ? 'text' : 'password';
            btn.setAttribute('aria-pressed', isHidden ? 'true' : 'false');
            const label = isHidden ? 'Ẩn mật khẩu' : 'Hiện mật khẩu';
            btn.setAttribute('aria-label', label);
            btn.title = label;
            btn.innerHTML = isHidden ? EYE_CLOSED_SVG : EYE_OPEN_SVG;
        });

        wrap.appendChild(btn);
    });
})();

// ---------------------------------------------------------
// 1. Mobile Menu Drawer Navigation (A11y, Escape key, Focus)
// ---------------------------------------------------------
(function initMobileNavigation() {
    const toggleBtn = document.getElementById('mobile-menu-toggle');
    const closeBtn = document.getElementById('mobile-close-btn');
    const sidebar = document.getElementById('portal-sidebar');
    const backdrop = document.getElementById('sidebar-backdrop');

    if (!toggleBtn || !sidebar || !backdrop) return;

    function openMobileMenu() {
        toggleBtn.setAttribute('aria-expanded', 'true');
        sidebar.classList.add('open');
        backdrop.classList.add('visible');
        document.body.classList.add('drawer-open');

        // Focus the first interactive element in sidebar or close button
        if (closeBtn) {
            closeBtn.focus();
        } else {
            const firstLink = sidebar.querySelector('a, button');
            if (firstLink) firstLink.focus();
        }
    }

    function closeMobileMenu() {
        toggleBtn.setAttribute('aria-expanded', 'false');
        sidebar.classList.remove('open');
        backdrop.classList.remove('visible');
        document.body.classList.remove('drawer-open');

        // Return focus to the trigger button for keyboard a11y
        toggleBtn.focus();
    }

    toggleBtn.addEventListener('click', () => {
        const isExpanded = toggleBtn.getAttribute('aria-expanded') === 'true';
        if (isExpanded) {
            closeMobileMenu();
        } else {
            openMobileMenu();
        }
    });

    if (closeBtn) {
        closeBtn.addEventListener('click', closeMobileMenu);
    }

    backdrop.addEventListener('click', closeMobileMenu);

    // Close on Escape key press
    window.addEventListener('keydown', (event) => {
        if (event.key === 'Escape' && sidebar.classList.contains('open')) {
            closeMobileMenu();
        }
    });
})();

// ---------------------------------------------------------
// 1b. Topbar Dropdowns & Account Popover
// ---------------------------------------------------------
(function initTopbarDropdowns() {
    const triggers = [...document.querySelectorAll('[data-dropdown-trigger]')];
    if (!triggers.length) return;

    function closeAll(exceptTrigger) {
        triggers.forEach((btn) => {
            if (btn === exceptTrigger) return;
            const targetId = btn.getAttribute('data-dropdown-trigger');
            const menu = targetId ? document.getElementById(targetId) : null;
            btn.setAttribute('aria-expanded', 'false');
            if (menu) menu.classList.remove('open');
        });
    }

    triggers.forEach((btn) => {
        const targetId = btn.getAttribute('data-dropdown-trigger');
        const menu = targetId ? document.getElementById(targetId) : null;
        if (!menu) return;

        btn.addEventListener('click', (event) => {
            event.stopPropagation();
            const isOpen = menu.classList.contains('open');
            closeAll(isOpen ? null : btn);
            btn.setAttribute('aria-expanded', isOpen ? 'false' : 'true');
            menu.classList.toggle('open', !isOpen);
        });
    });

    document.addEventListener('click', (event) => {
        if (!event.target.closest('.topbar-dropdown')) {
            closeAll(null);
        }
    });

    window.addEventListener('keydown', (event) => {
        if (event.key === 'Escape') {
            closeAll(null);
        }
    });
})();

// ---------------------------------------------------------
// 1c. Display Font-Size Preferences (Nhỏ / Vừa / Lớn)
// ---------------------------------------------------------
(function initDisplayPreferences() {
    const buttons = [...document.querySelectorAll('[data-font-size-btn]')];
    if (!buttons.length) return;

    function applyFontSize(size) {
        const normalized = (size === 'sm' || size === 'lg') ? size : 'md';
        document.documentElement.dataset.fontSize = normalized;
        buttons.forEach((btn) => {
            const active = btn.getAttribute('data-font-size-btn') === normalized;
            btn.classList.toggle('active', active);
            btn.setAttribute('aria-pressed', active ? 'true' : 'false');
        });
        try {
            localStorage.setItem('ef_font_size', normalized);
        } catch { }
    }

    let saved = 'md';
    try {
        saved = localStorage.getItem('ef_font_size') || 'md';
    } catch { }
    applyFontSize(saved);

    buttons.forEach((btn) => {
        btn.addEventListener('click', () => {
            applyFontSize(btn.getAttribute('data-font-size-btn'));
        });
    });
})();

// ---------------------------------------------------------
// 2. Confirmation Dialogs (Forms with data-confirm)
// ---------------------------------------------------------
document.querySelectorAll('[data-confirm]').forEach((form) => {
    form.addEventListener('submit', (event) => {
        const message = form.dataset.confirm || 'Bạn có chắc chắn muốn thực hiện thao tác này?';
        if (!confirm(message)) {
            event.preventDefault();
        }
    });
});

// ---------------------------------------------------------
// 3. Speech Synthesis for Listening Exercises
// ---------------------------------------------------------
document.querySelectorAll('[data-speak]').forEach((button) => {
    button.addEventListener('click', () => {
        if (!('speechSynthesis' in window)) {
            alert('Trình duyệt của bạn chưa hỗ trợ tính năng phát âm SpeechSynthesis.');
            return;
        }

        speechSynthesis.cancel();
        const text = button.dataset.speak || '';
        const speech = new SpeechSynthesisUtterance(text);
        speech.lang = 'en-US';
        speech.rate = 0.85;
        speechSynthesis.speak(speech);
    });
});

window.addEventListener('pagehide', () => {
    if ('speechSynthesis' in window) {
        speechSynthesis.cancel();
    }
});

// ---------------------------------------------------------
// 4. Interactive Exercises: Matching & Order Question Types
// ---------------------------------------------------------
// Matching: compile dropdown pairs into JSON map
document.querySelectorAll('[data-exercise="matching"]').forEach((form) => {
    form.addEventListener('submit', () => {
        const map = {};
        form.querySelectorAll('[data-match-key]').forEach((select) => {
            map[select.dataset.matchKey] = select.value;
        });

        if (form.elements.Answer) {
            form.elements.Answer.value = JSON.stringify(map);
        }
    });
});

// Order: click words between bank and answer box
document.querySelectorAll('[data-exercise="order"]').forEach((form) => {
    const answerBox = form.querySelector('[data-word-answer]');
    const bank = form.querySelector('.word-bank');

    if (!answerBox || !bank) return;

    form.querySelectorAll('[data-word]').forEach((button) => {
        button.addEventListener('click', () => {
            if (button.parentNode === bank) {
                answerBox.appendChild(button);
            } else {
                bank.appendChild(button);
            }

            const chosenWords = [...answerBox.querySelectorAll('[data-word]')].map((item) => item.dataset.word);
            if (form.elements.Answer) {
                form.elements.Answer.value = JSON.stringify(chosenWords);
            }
        });
    });
});

// ---------------------------------------------------------
// 5. Coach Text Area Word & Character Counter
// ---------------------------------------------------------
const coachTextArea = document.querySelector('textarea[name="Text"]');
const counterDisplay = document.querySelector('[data-word-count]');

if (coachTextArea && counterDisplay) {
    const updateCount = () => {
        const val = coachTextArea.value.trim();
        const wordCount = val ? val.split(/\s+/).length : 0;
        const charCount = coachTextArea.value.length;
        counterDisplay.textContent = `${wordCount} từ · ${charCount}/10000 ký tự`;
    };

    coachTextArea.addEventListener('input', updateCount);
    updateCount();
}

// ---------------------------------------------------------
// 6. Speaking Coach Audio Recorder & Visualizer (No innerHTML)
// ---------------------------------------------------------
document.querySelectorAll('[data-audio-form]').forEach((form) => {
    const startBtn = form.querySelector('[data-record]');
    const stopBtn = form.querySelector('[data-stop]');
    const resetBtn = form.querySelector('[data-reset]');
    const uploadBtn = form.querySelector('[data-upload]');
    const statusElem = form.querySelector('[data-audio-status]');
    const resultElem = form.querySelector('[data-audio-result]');
    const previewAudio = form.querySelector('[data-audio-preview]');
    const liveTranscriptElem = form.querySelector('[data-live-transcript]');
    const canvas = form.querySelector('canvas');

    if (!startBtn || !stopBtn || !resetBtn || !uploadBtn || !statusElem || !resultElem || !canvas) return;

    let generation = 0;
    let stream = null;
    let recorder = null;
    let audioContext = null;
    let frameId = null;
    let timerId = null;
    let recordedBlob = null;
    let previewUrl = null;
    let speechRec = null;
    let liveTranscript = '';
    let acquiring = false;

    async function convertBlobToMonoWav16k(inputBlob) {
        const AudioCtx = window.AudioContext || window.webkitAudioContext;
        if (!AudioCtx || typeof OfflineAudioContext === 'undefined') return inputBlob;
        let decodeCtx = null;
        try {
            decodeCtx = new AudioCtx();
            const arrBuf = await inputBlob.arrayBuffer();
            const decoded = await decodeCtx.decodeAudioData(arrBuf);
            const targetRate = 16000;
            const frameCount = Math.max(1, Math.ceil(decoded.duration * targetRate));
            const offline = new OfflineAudioContext(1, frameCount, targetRate);
            const src = offline.createBufferSource();
            src.buffer = decoded;
            src.connect(offline.destination);
            src.start(0);
            const rendered = await offline.startRendering();
            const samples = rendered.getChannelData(0);

            const wavBuffer = new ArrayBuffer(44 + samples.length * 2);
            const view = new DataView(wavBuffer);
            const writeStr = (offset, s) => {
                for (let i = 0; i < s.length; i++) view.setUint8(offset + i, s.charCodeAt(i));
            };
            writeStr(0, 'RIFF');
            view.setUint32(4, 36 + samples.length * 2, true);
            writeStr(8, 'WAVE');
            writeStr(12, 'fmt ');
            view.setUint32(16, 16, true);
            view.setUint16(20, 1, true); // PCM
            view.setUint16(22, 1, true); // Mono
            view.setUint32(24, targetRate, true);
            view.setUint32(28, targetRate * 2, true);
            view.setUint16(32, 2, true);
            view.setUint16(34, 16, true);
            writeStr(36, 'data');
            view.setUint32(40, samples.length * 2, true);

            let offset = 44;
            for (let i = 0; i < samples.length; i++) {
                const s = Math.max(-1, Math.min(1, samples[i]));
                view.setInt16(offset, s < 0 ? s * 0x8000 : s * 0x7fff, true);
                offset += 2;
            }
            return new Blob([wavBuffer], { type: 'audio/wav' });
        } catch {
            return inputBlob;
        } finally {
            if (decodeCtx) decodeCtx.close().catch(() => {});
        }
    }

    function stopSpeechRec() {
        if (speechRec) {
            try { speechRec.stop(); } catch {}
            speechRec = null;
        }
    }

    function releaseTracks() {
        stopSpeechRec();
        if (stream) {
            stream.getTracks().forEach((track) => track.stop());
            stream = null;
        }
        if (frameId) {
            cancelAnimationFrame(frameId);
            frameId = null;
        }
        if (timerId) {
            clearInterval(timerId);
            timerId = null;
        }
        if (audioContext) {
            audioContext.close().catch(() => {});
            audioContext = null;
        }
    }

    function discardRecording() {
        generation++;
        acquiring = false;

        if (recorder) {
            recorder.onstop = null;
            recorder.ondataavailable = null;
            if (recorder.state !== 'inactive') {
                recorder.stop();
            }
        }
        recorder = null;

        releaseTracks();
        recordedBlob = null;
        liveTranscript = '';
        if (previewUrl) {
            URL.revokeObjectURL(previewUrl);
            previewUrl = null;
        }
        if (previewAudio) {
            previewAudio.src = '';
            previewAudio.style.display = 'none';
        }
        if (liveTranscriptElem) {
            liveTranscriptElem.textContent = '';
            liveTranscriptElem.style.display = 'none';
        }

        startBtn.disabled = false;
        stopBtn.disabled = true;
        uploadBtn.disabled = true;
        resultElem.textContent = '';

        const ctx = canvas.getContext('2d');
        if (ctx) {
            ctx.clearRect(0, 0, canvas.width, canvas.height);
        }
    }

    function finishRecording() {
        if (recorder && recorder.state === 'recording') {
            recorder.stop();
        }
        releaseTracks();
        stopBtn.disabled = true;
        startBtn.disabled = false;
    }

    startBtn.addEventListener('click', async () => {
        if (acquiring || (recorder && recorder.state === 'recording')) return;

        discardRecording();
        acquiring = true;
        startBtn.disabled = true;
        statusElem.textContent = 'Đang chờ cấp quyền microphone từ trình duyệt...';
        const currentReq = ++generation;

        try {
            if (!navigator.mediaDevices?.getUserMedia || !window.MediaRecorder) {
                throw new Error('Trình duyệt chưa hỗ trợ ghi âm trực tiếp. Hãy sử dụng ô văn bản.');
            }

            const micStream = await navigator.mediaDevices.getUserMedia({ audio: true });
            if (currentReq !== generation) {
                micStream.getTracks().forEach((track) => track.stop());
                return;
            }
            stream = micStream;

            audioContext = new (window.AudioContext || window.webkitAudioContext)();
            const analyser = audioContext.createAnalyser();
            analyser.fftSize = 256;
            audioContext.createMediaStreamSource(stream).connect(analyser);

            const buffer = new Uint8Array(analyser.frequencyBinCount);
            const ctx = canvas.getContext('2d');

            const drawWave = () => {
                if (currentReq !== generation) return;
                analyser.getByteFrequencyData(buffer);
                ctx.clearRect(0, 0, canvas.width, canvas.height);
                ctx.fillStyle = '#2563eb';

                const barWidth = 3;
                const totalBars = buffer.length;
                for (let i = 0; i < totalBars; i++) {
                    const h = (buffer[i] / 255) * canvas.height;
                    const x = (i * canvas.width) / totalBars;
                    const y = (canvas.height - h) / 2;
                    ctx.fillRect(x, y, barWidth, h);
                }
                frameId = requestAnimationFrame(drawWave);
            };
            drawWave();

            const chunks = [];
            let totalBytes = 0;
            recorder = new MediaRecorder(stream);
            const activeRecorder = recorder;

            activeRecorder.ondataavailable = (event) => {
                if (currentReq !== generation) return;
                totalBytes += event.data.size;
                if (totalBytes > 10 * 1024 * 1024) {
                    discardRecording();
                    statusElem.textContent = 'Tệp âm thanh vượt quá 10 MB. Hãy thu ngắn hơn.';
                    return;
                }
                chunks.push(event.data);
            };

            activeRecorder.onstop = async () => {
                if (currentReq !== generation) return;
                const mime = (activeRecorder.mimeType || 'audio/webm').split(';')[0];
                const rawBlob = new Blob(chunks, { type: mime });
                statusElem.textContent = 'Đang chuẩn hóa bản ghi âm (WAV 16kHz)...';
                recordedBlob = rawBlob.size > 0 ? await convertBlobToMonoWav16k(rawBlob) : rawBlob;
                if (currentReq !== generation) return;

                if (previewAudio && recordedBlob.size > 0) {
                    if (previewUrl) URL.revokeObjectURL(previewUrl);
                    previewUrl = URL.createObjectURL(recordedBlob);
                    previewAudio.src = previewUrl;
                    previewAudio.style.display = 'block';
                }

                uploadBtn.disabled = recordedBlob.size === 0;
                statusElem.textContent = liveTranscript.trim().length >= 10
                    ? 'Đã ghi âm và nhận diện xong giọng nói. Bạn có thể nghe lại rồi bấm "Gửi bài nói".'
                    : 'Đã hoàn tất ghi âm (WAV). Bạn có thể nghe lại rồi bấm "Gửi bài nói" để hệ thống phân tích.';
            };

            // Khởi chạy nhận diện giọng nói trực tiếp của trình duyệt (Edge/Chrome); nếu Brave chặn thì bỏ qua mượt và dùng WAV STT ở server
            const SpeechRecognitionCtor = window.SpeechRecognition || window.webkitSpeechRecognition;
            if (SpeechRecognitionCtor) {
                try {
                    const rec = new SpeechRecognitionCtor();
                    rec.lang = 'en-US';
                    rec.continuous = true;
                    rec.interimResults = true;
                    let finalText = '';
                    rec.onresult = (ev) => {
                        if (currentReq !== generation) return;
                        let interim = '';
                        for (let i = ev.resultIndex; i < ev.results.length; i++) {
                            const chunk = ev.results[i][0].transcript;
                            if (ev.results[i].isFinal) finalText += chunk + ' ';
                            else interim += chunk;
                        }
                        liveTranscript = (finalText + interim).trim();
                        if (liveTranscriptElem && liveTranscript) {
                            liveTranscriptElem.textContent = '📝 Nhận diện trực tiếp: "' + liveTranscript + '"';
                            liveTranscriptElem.style.display = 'block';
                        }
                    };
                    rec.onerror = () => { /* Brave/offline fallback silently to WAV server STT */ };
                    rec.start();
                    speechRec = rec;
                } catch {
                    speechRec = null;
                }
            }

            activeRecorder.start(200);
            let elapsedSeconds = 0;
            timerId = setInterval(() => {
                elapsedSeconds++;
                statusElem.textContent = `Đang ghi âm: ${elapsedSeconds} / 60 giây`;
                if (elapsedSeconds >= 60) {
                    finishRecording();
                }
            }, 1000);

            stopBtn.disabled = false;
            statusElem.textContent = 'Đang ghi âm...';
        } catch (error) {
            if (currentReq === generation) {
                discardRecording();
                statusElem.textContent = error.name === 'NotAllowedError'
                    ? 'Bạn chưa cho phép truy cập microphone. Bạn có thể chuyển sang luyện tập bằng văn bản.'
                    : error.message;
            }
        } finally {
            if (currentReq === generation) {
                acquiring = false;
            }
        }
    });

    stopBtn.addEventListener('click', finishRecording);
    resetBtn.addEventListener('click', () => {
        discardRecording();
        statusElem.textContent = 'Đã đặt lại. Sẵn sàng ghi âm lại.';
    });

    window.addEventListener('pagehide', discardRecording);

    form.addEventListener('submit', async (event) => {
        event.preventDefault();
        if (!recordedBlob) return;

        uploadBtn.disabled = true;
        const currentReq = generation;
        const formData = new FormData(form);
        const fileName = recordedBlob.type === 'audio/wav' ? 'recording.wav' : 'recording.webm';
        formData.append('audio', recordedBlob, fileName);

        const examSelect = document.querySelector('#exam');
        if (examSelect) {
            formData.append('exam', examSelect.value);
        }

        const topicSelect = document.querySelector('#coach-topic-select');
        if (topicSelect && topicSelect.value) {
            formData.append('topicId', topicSelect.value);
        }

        if (liveTranscript && liveTranscript.trim().length >= 10) {
            formData.append('transcript', liveTranscript.trim());
        }

        const nonceInput = form.querySelector('[name="nonce"]');
        if (!nonceInput || !nonceInput.value) {
            statusElem.textContent = 'Phiên gửi bài không hợp lệ. Hãy tải lại trang để nhận mã mới.';
            uploadBtn.disabled = false;
            return;
        }

        statusElem.textContent = 'Đang gửi tệp âm thanh vào hàng đợi...';

        try {
            const response = await fetch(form.action, {
                method: 'POST',
                headers: {
                    'Accept': 'application/json'
                },
                body: formData
            });

            const initialData = await response.json();
            if (!response.ok) {
                throw new Error(initialData.error || 'Không thể tiếp nhận yêu cầu.');
            }

            // The server accepted this nonce. Rotate immediately, even if the user has
            // already reset the recording while the request was in flight. A network
            // failure before a receipt keeps the old nonce for an idempotent retry.
            if (typeof initialData.nonce !== 'string' || !initialData.nonce) {
                throw new Error('Máy chủ chưa cấp mã cho lượt ghi âm tiếp theo. Hãy tải lại trang.');
            }
            nonceInput.value = initialData.nonce;
            if (currentReq !== generation) return;

            const jobId = initialData.jobId;
            statusElem.textContent = 'Đã vào hàng đợi (Mã #' + jobId.substring(0, 8) + '). Đang chờ máy chủ xử lý...';

            // One-shot scheduled polling with bounded backoff and Retry-After
            let pollAttempts = 0;
            const maxPollAttempts = 75; // 75 attempts (~150s, đủ cho cả lần nạp model Ollama đầu tiên)
            let baseInterval = 2000;
            let currentInterval = baseInterval;
            const maxInterval = 30000;
            let pollTimer = null;
            let isPolling = false;
            let isTerminal = false;

            function schedulePoll(delayMs) {
                if (isTerminal || currentReq !== generation) return;
                if (pollTimer) {
                    if (typeof clearTimeout === 'function') clearTimeout(pollTimer);
                    if (typeof clearInterval === 'function') clearInterval(pollTimer);
                }
                const scheduler = typeof setTimeout === 'function' ? setTimeout : setInterval;
                pollTimer = scheduler(pollStep, Math.max(500, delayMs));
            }

            async function pollStep() {
                if (isTerminal || currentReq !== generation) {
                    if (pollTimer && typeof clearInterval === 'function') clearInterval(pollTimer);
                    return;
                }
                if (isPolling) return; // Prevent overlapping polls
                isPolling = true;

                pollAttempts++;
                if (pollAttempts > maxPollAttempts) {
                    isTerminal = true;
                    if (pollTimer && typeof clearInterval === 'function') clearInterval(pollTimer);
                    statusElem.textContent = 'Quá thời gian chờ phản hồi trực tiếp. Bạn có thể xem kết quả trong Lịch sử đánh giá.';
                    uploadBtn.disabled = false;
                    isPolling = false;
                    return;
                }

                try {
                    const statusRes = await fetch(`/Coach/Status/${jobId}`, {
                        headers: { 'Accept': 'application/json' }
                    });

                    if (statusRes.status === 403 || statusRes.redirected || (statusRes.url && statusRes.url.includes('/Account/Denied'))) {
                        isTerminal = true;
                        if (pollTimer && typeof clearInterval === 'function') clearInterval(pollTimer);
                        statusElem.textContent = 'Từ chối truy cập: Không có quyền xem công việc này.';
                        uploadBtn.disabled = false;
                        return;
                    }

                    if (statusRes.status === 429) {
                        let retrySec = 5;
                        const retryHeader = statusRes.headers && typeof statusRes.headers.get === 'function' ? statusRes.headers.get('Retry-After') : null;
                        if (retryHeader) {
                            const parsed = parseInt(retryHeader, 10);
                            if (!isNaN(parsed) && parsed > 0) retrySec = parsed;
                        }
                        statusElem.textContent = `Máy chủ đang bận (429 Too Many Requests). Đang chờ ${retrySec} giây...`;
                        schedulePoll(retrySec * 1000);
                        return;
                    }

                    if (!statusRes.ok) {
                        currentInterval = Math.min(currentInterval * 1.5, maxInterval);
                        statusElem.textContent = `Máy chủ phản hồi trạng thái ${statusRes.status}. Đang thử lại sau ${Math.round(currentInterval / 1000)} giây...`;
                        schedulePoll(currentInterval);
                        return;
                    }

                    const statusData = await statusRes.json();
                    if (currentReq !== generation) {
                        isTerminal = true;
                        if (pollTimer && typeof clearInterval === 'function') clearInterval(pollTimer);
                        return;
                    }

                    if (statusData.status === 'Pending') {
                        currentInterval = baseInterval;
                        statusElem.textContent = `Đang trong hàng đợi (Pending · lượt ${pollAttempts})...`;
                        schedulePoll(currentInterval);
                    } else if (statusData.status === 'Processing') {
                        currentInterval = baseInterval;
                        statusElem.textContent = 'Đang phân tích âm thanh và đánh giá (Processing)...';
                        schedulePoll(currentInterval);
                    } else if (statusData.status === 'Succeeded') {
                        isTerminal = true;
                        if (pollTimer && typeof clearInterval === 'function') clearInterval(pollTimer);
                        uploadBtn.disabled = false;
                        const res = statusData.result;
                        if (!res) {
                            statusElem.textContent = 'Đánh giá hoàn tất nhưng không có kết quả chi tiết.';
                            return;
                        }

                        // Render purely via textContent (STRICTLY NO innerHTML)
                        const feedbackLines = (res.feedback || []).map((item) => `• ${item.suggestion} — ${item.reason}`);
                        const scoreLines = Object.entries(res.scores || {})
                            .map(([k, v]) => `  ${k}: ${v !== null && v !== undefined ? Number(v).toFixed(1) + '/9.0' : 'Chưa đo (Minh họa)'}`);

                        const cefrDisplay = res.cefr ? `Cấp độ ước lượng: CEFR ${res.cefr}` : 'Cấp độ ước lượng: Minh họa theo quy tắc (Không đo điểm / Không cấp CEFR)';
                        const outputLines = [
                            res.mode === 'mock' ? '=== Góp ý minh họa theo quy tắc (Mock) ===' : '=== Góp ý từ mô hình AI (Live) ===',
                            cefrDisplay,
                            'Điểm thành phần:',
                            ...scoreLines,
                            res.transcript ? `Bản chuyển giọng nói: "${res.transcript}"` : 'Chưa có bản chuyển giọng nói.',
                            ...feedbackLines,
                            res.rewrite ? `Gợi ý viết lại tự nhiên hơn:\n${res.rewrite}` : '',
                            res.disclaimer || ''
                        ];

                        resultElem.textContent = outputLines.filter(Boolean).join('\n\n');
                        statusElem.textContent = 'Đã nhận kết quả đánh giá.';

                        // The next nonce was already supplied by the accepted upload.
                    } else if (statusData.status === 'Failed') {
                        isTerminal = true;
                        if (pollTimer && typeof clearInterval === 'function') clearInterval(pollTimer);
                        uploadBtn.disabled = false;
                        statusElem.textContent = 'Đánh giá không thành công: ' + (statusData.errorMessage || 'Lỗi xử lý.');
                        resultElem.textContent = '';
                    } else {
                        currentInterval = Math.min(currentInterval * 1.5, maxInterval);
                        schedulePoll(currentInterval);
                    }
                } catch (pollErr) {
                    currentInterval = Math.min(currentInterval * 1.5, maxInterval);
                    statusElem.textContent = `Kết nối mạng gián đoạn. Đang thử lại sau ${Math.round(currentInterval / 1000)} giây...`;
                    schedulePoll(currentInterval);
                } finally {
                    isPolling = false;
                }
            }

            schedulePoll(baseInterval);

        } catch (error) {
            if (currentReq === generation) {
                statusElem.textContent = error.message;
                uploadBtn.disabled = false;
            }
        }
    });
});
