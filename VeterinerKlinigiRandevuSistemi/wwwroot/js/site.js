
$(function () {
    setTimeout(function () {
        $('.alert.otomatik-kapan').each(function () {
            bootstrap.Alert.getOrCreateInstance(this).close();
        });
    }, 5000);
});