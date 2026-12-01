// ============================================
// Swiper bootstrap
// ============================================
// A strip is only rendered when it has rows, so each slider is created only when its
// markup exists; otherwise Swiper throws and the later sliders never start.
const initSwiper = (selector, config) => {
    if (!document.querySelector(selector)) return;
    new Swiper(selector, config);
};

// ============================================
// Courses Section Swiper
// ============================================
initSwiper(".courses-swiper", {
    slidesPerView: 1,
    spaceBetween: 16,
    loop: true,
    speed: 500,
    observer: true,
    observeParents: true,
    pagination: {
        el: ".courses-pagination",
        clickable: true,
    },
    autoplay: {
        delay: 3000,
        disableOnInteraction: false,
        pauseOnMouseEnter: true,
    },
    breakpoints: {
        640: { slidesPerView: 2, spaceBetween: 20 },
        1024: { slidesPerView: 3, spaceBetween: 24 },
    },
});

// ============================================
// Articles Section Swiper
// ============================================
initSwiper(".articles-swiper", {
    dir: "rtl",
    slidesPerView: 1,
    spaceBetween: 16,
    loop: true,
    speed: 500,
    observer: true,
    observeParents: true,
    pagination: {
        el: ".articles-pagination",
        clickable: true,
    },
    autoplay: {
        delay: 3000,
        disableOnInteraction: false,
        pauseOnMouseEnter: true,
    },
    breakpoints: {
        640: { slidesPerView: 2, spaceBetween: 20 },
        1024: { slidesPerView: 3, spaceBetween: 24 },
    },
});
