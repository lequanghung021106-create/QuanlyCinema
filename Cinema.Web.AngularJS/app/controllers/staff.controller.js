(function () {
  'use strict';

  angular.module('cinemaApp').controller('StaffController', [
    'CinemaApiService', 'ToastService', 'ErrorHelper',
    function (CinemaApiService, ToastService, ErrorHelper) {
      var vm = this;

      vm.qrCode = '';
      vm.busy = false;
      vm.lastScan = null;
      vm.scanLogs = [];

      vm.submitCheckIn = function () {
        var code = (vm.qrCode || '').trim();
        if (!code) return;

        vm.busy = true;
        CinemaApiService.checkInQr(code).then(function (res) {
          vm.busy = false;
          var message = typeof res === 'string' ? res : 'Check-in hợp lệ.';
          vm.lastScan = { ok: true, qrCode: code, message: message, time: new Date().toISOString() };
          vm.scanLogs.unshift(vm.lastScan);
          vm.qrCode = '';
          ToastService.success(message, 'Check-in thành công');
        }, function (err) {
          vm.busy = false;
          ErrorHelper.parse(err, 'Mã QR không hợp lệ hoặc vé đã được sử dụng.').then(function (msg) {
            vm.lastScan = { ok: false, qrCode: code, message: msg, time: new Date().toISOString() };
            vm.scanLogs.unshift(vm.lastScan);
            ToastService.error(msg, 'Check-in bị từ chối');
          });
        });
      };
    }
  ]);
})();
