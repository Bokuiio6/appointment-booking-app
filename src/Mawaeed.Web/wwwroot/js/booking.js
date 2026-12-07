// اختيار الموعد من غير ما الصفحة تتعمل لها إعادة تحميل.
// من غير الجافاسكريبت كل موعد لينك عادي والسيرفر بيعرضه مختار.
(function () {
    var form = document.getElementById('booking-form');
    if (!form) { return; }

    var slotInput = document.getElementById('slot-input');
    var submit = form.querySelector('[data-submit]');
    var timeLabel = form.querySelector('[data-summary="time"]');
    var slots = Array.prototype.slice.call(form.querySelectorAll('.slot[data-slot]'));

    slots.forEach(function (slot) {
        slot.addEventListener('click', function (event) {
            if (event.metaKey || event.ctrlKey || event.shiftKey || event.button !== 0) { return; }
            event.preventDefault();

            slots.forEach(function (other) { other.classList.remove('is-selected'); });
            slot.classList.add('is-selected');

            if (slotInput) { slotInput.value = slot.getAttribute('data-slot'); }
            if (timeLabel) { timeLabel.textContent = slot.getAttribute('data-label') || slot.getAttribute('data-slot'); }
            if (submit) { submit.disabled = false; }

            if (window.innerWidth < 1024) {
                var panel = document.getElementById('patient-panel');
                if (panel) { panel.scrollIntoView({ behavior: 'smooth', block: 'start' }); }
            }

            var name = document.getElementById('Form_Name');
            if (name && !name.value) { name.focus({ preventScroll: true }); }
        });
    });
})();

// خلي اليوم المختار ظاهر في نص شريط الأيام مهما كان عرض الشاشة.
(function () {
    var strip = document.querySelector('.day-strip');
    var active = strip && strip.querySelector('.day-chip.is-active');
    if (!active) { return; }

    requestAnimationFrame(function () {
        active.scrollIntoView({ block: 'nearest', inline: 'center' });
    });
})();
