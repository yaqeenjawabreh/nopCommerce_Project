$(window).on('load', function () {
    function handleOwlCarouselControl(element, show) {
        if (show) {
            $(element).find('.owl-controls').show();
        }
        else {
            $(element).find('.owl-controls').hide();
        }
    }

    function checkclasses(element) {
        var total = $(element).find('.owl-stage .owl-item.active').length;

        $(element).find('.owl-stage .owl-item').removeClass('firstactiveitem');

        $(element).find('.owl-stage .owl-item.active').each(function (index) {
            if (index === 0) {
                // this is the first one
                $(this).addClass('firstactiveitem');
            }
            //if (index === total - 1 && total > 1) {
            //    // this is the last one
            //    $(this).addClass('lastactiveitem');
            //}
        });
    }

    var owl0 = $(".owl-carousel");
    owl0.on('initialized.owl.carousel', function (event) {
        handleOwlCarouselControl(event.target, event.page.count > 1);
        checkclasses(event.target);
    });
    owl0.on('resized.owl.carousel', function (event) {
        handleOwlCarouselControl(event.target, event.page.count > 1);
    });
    owl0.on('translated.owl.carousel', function (event) {
        checkclasses(event.target);
    });

    owl0.owlCarousel({
        responsive: {
            0: {
                items: 1
            },
            576: {
                items: 2
            },
            768: {
                items: 3
            },
            992: {
                items: 4
            },
            1200: {
                items: 6
            }
        },
        nav: true,
        rtl: true,
    });

//checkclasses();
////owl0.on('translated.owl.carousel', function (event) {
////    checkclasses();
////});
});