(function () {
  'use strict';

  angular.module('cinemaApp').controller('TicketsController', [
    'CinemaApiService', 'AuthService', 'ToastService', 'ErrorHelper',
    function (CinemaApiService, AuthService, ToastService, ErrorHelper) {
      var vm = this;

      vm.activeTab = 'pdf';
      vm.history = CinemaApiService.getLocalHistory();
      vm.busy = false;

      vm.pdfForm = { targetId: '' };
      vm.changeForm = { ticketId: '', newSeatId: '', helperShowtimeId: '' };
      vm.availableSeats = [];
      vm.refundForm = { ticketId: '', reason: 'Thay đổi kế hoạch cá nhân' };
      vm.refundResult = null;

      vm.useReservationId = function (id) {
        vm.pdfForm.targetId = id;
        vm.activeTab = 'pdf';
        vm.downloadPdf();
      };

      vm.downloadPdf = function () {
        if (!vm.pdfForm.targetId || !vm.pdfForm.targetId.trim()) return;
        vm.busy = true;
        CinemaApiService.downloadTicketPdf(vm.pdfForm.targetId.trim()).then(function (info) {
          vm.busy = false;
          ToastService.success('Đã tải xuống ' + info.filename + ' (' + Math.round(info.size / 1024) + ' KB).', 'Xuất PDF thành công');
        }, function (err) {
          vm.busy = false;
          ErrorHelper.parse(err, 'Không tìm thấy vé/hóa đơn khớp mã đã nhập.').then(function (msg) {
            ToastService.error(msg, 'Không thể xuất PDF');
          });
        });
      };

      vm.loadHelperSeats = function () {
        var sid = Number(vm.changeForm.helperShowtimeId);
        if (!sid) return;
        CinemaApiService.getSeatMap(sid).then(function (seats) {
          vm.availableSeats = (Array.isArray(seats) ? seats : []).filter(function (s) {
            return s.bookingStatus === 'Available';
          });
          if (vm.availableSeats.length === 0) {
            ToastService.info('Suất chiếu #' + sid + ' hiện không còn ghế trống.');
          }
        }, function (err) {
          ErrorHelper.parse(err, 'Không tải được ghế của suất chiếu.').then(function (msg) {
            ToastService.error(msg);
          });
        });
      };

      vm.submitChangeSeat = function () {
        if (!vm.changeForm.ticketId || !vm.changeForm.newSeatId) return;
        vm.busy = true;
        CinemaApiService.changeSeat({
          ticketId: vm.changeForm.ticketId.trim(),
          newSeatId: Number(vm.changeForm.newSeatId)
        }).then(function (res) {
          vm.busy = false;
          ToastService.success(typeof res === 'string' ? res : 'Đổi ghế thành công.');
        }, function (err) {
          vm.busy = false;
          ErrorHelper.parse(err, 'Đổi ghế thất bại.').then(function (msg) {
            ToastService.error(msg, 'Lỗi đổi ghế');
          });
        });
      };

      vm.submitRefund = function () {
        if (!vm.refundForm.ticketId) return;
        vm.busy = true;
        vm.refundResult = null;
        var user = AuthService.getCurrentUser();
        CinemaApiService.refundTicket({
          ticketId: vm.refundForm.ticketId.trim(),
          userId: (user && user.userId) || 0,
          reason: vm.refundForm.reason || 'Khách hàng yêu cầu hoàn vé'
        }).then(function (res) {
          vm.busy = false;
          vm.refundResult = res;
          ToastService.success('Xử lý hoàn vé thành công!', 'Hoàn vé');
        }, function (err) {
          vm.busy = false;
          ErrorHelper.parse(err, 'Không thể hoàn vé (kiểm tra trạng thái vé hoặc thời gian trước giờ chiếu).').then(function (msg) {
            ToastService.error(msg, 'Hoàn vé thất bại');
          });
        });
      };
    }
  ]);
})();
