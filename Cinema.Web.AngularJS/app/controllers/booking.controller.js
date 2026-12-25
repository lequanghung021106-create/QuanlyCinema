(function () {
  'use strict';

  angular.module('cinemaApp').controller('BookingController', [
    '$routeParams', '$location', '$interval', '$scope', 'CinemaApiService', 'AuthService', 'ToastService', 'ErrorHelper',
    function ($routeParams, $location, $interval, $scope, CinemaApiService, AuthService, ToastService, ErrorHelper) {
      var vm = this;

      vm.showtimeId = Number($routeParams.showtimeId);
      vm.showtime = null;
      vm.rows = [];
      vm.loading = true;
      vm.error = '';

      vm.selectedSeats = [];
      vm.holding = false;
      vm.paying = false;
      vm.downloadingPdf = false;

      vm.holdResult = null;       // { reservationId, seatCodes, totalAmount }
      vm.paymentDone = false;
      vm.secondsLeft = 0;
      var timerPromise = null;

      vm.paymentMethods = ['VNPay', 'Momo', 'ZaloPay', 'Cash', 'Card'];
      vm.paymentForm = {
        paymentMethod: 'VNPay',
        transactionId: ''
      };

      vm.currentUser = function () {
        return AuthService.getCurrentUser();
      };

      vm.canBook = function () {
        return AuthService.hasAnyRole(['Admin', 'Staff', 'Customer']);
      };

      vm.posterForShowtime = function () {
        return CinemaApiService.resolvePoster(vm.showtime);
      };

      vm.fallbackPosterForShowtime = function () {
        return CinemaApiService.fallbackPoster(vm.showtime);
      };

      function generateTxnId() {
        return 'TXN_' + Date.now() + '_' + Math.floor(1000 + Math.random() * 9000);
      }

      function buildRows(seats) {
        var rowMap = {};
        (seats || []).forEach(function (seat) {
          var code = seat.seatCode || '';
          var match = /^([A-Za-z]+)(\d+)$/.exec(code);
          var rowLetter = match ? match[1].toUpperCase() : (code.charAt(0) || '?');
          var seatNum = match ? Number(match[2]) : 0;
          seat._row = rowLetter;
          seat._num = seatNum;
          if (!rowMap[rowLetter]) rowMap[rowLetter] = [];
          rowMap[rowLetter].push(seat);
        });

        return Object.keys(rowMap).sort().map(function (letter) {
          var list = rowMap[letter].sort(function (a, b) { return a._num - b._num; });
          return { letter: letter, seats: list };
        });
      }

      vm.loadSeatMap = function () {
        vm.loading = true;
        vm.error = '';
        CinemaApiService.getSeatMap(vm.showtimeId).then(function (seats) {
          vm.rows = buildRows(seats);
          // Reconcile selectedSeats with refreshed availability
          var availableMap = {};
          (seats || []).forEach(function (s) {
            if (s.bookingStatus === 'Available') availableMap[s.seatId] = s;
          });
          vm.selectedSeats = vm.selectedSeats.filter(function (sel) {
            return !!availableMap[sel.seatId];
          });
          vm.loading = false;
        }, function (err) {
          vm.loading = false;
          ErrorHelper.parse(err, 'Không tải được sơ đồ ghế.').then(function (msg) {
            vm.error = msg;
          });
        });
      };

      vm.loadShowtimeMeta = function () {
        CinemaApiService.getShowtimes().then(function (list) {
          if (Array.isArray(list)) {
            for (var i = 0; i < list.length; i++) {
              if (Number(list[i].id) === vm.showtimeId) {
                vm.showtime = list[i];
                break;
              }
            }
          }
        });
      };

      vm.isSelected = function (seat) {
        for (var i = 0; i < vm.selectedSeats.length; i++) {
          if (vm.selectedSeats[i].seatId === seat.seatId) return true;
        }
        return false;
      };

      vm.toggleSeat = function (seat) {
        if (seat.bookingStatus !== 'Available' || vm.holdResult) return;
        var idx = -1;
        for (var i = 0; i < vm.selectedSeats.length; i++) {
          if (vm.selectedSeats[i].seatId === seat.seatId) {
            idx = i;
            break;
          }
        }
        if (idx >= 0) {
          vm.selectedSeats.splice(idx, 1);
        } else {
          if (vm.selectedSeats.length >= 8) {
            ToastService.info('Mỗi đơn chỉ nên chọn tối đa 8 ghế cùng lúc.', 'Giới hạn chọn ghế');
            return;
          }
          vm.selectedSeats.push(seat);
        }
      };

      vm.totalSelectedPrice = function () {
        return vm.selectedSeats.reduce(function (sum, s) { return sum + (Number(s.finalPrice) || 0); }, 0);
      };

      vm.selectedSeatCodes = function () {
        return vm.selectedSeats.map(function (s) { return s.seatCode; }).join(', ');
      };

      function startCountdown(seconds) {
        stopCountdown();
        vm.secondsLeft = seconds;
        timerPromise = $interval(function () {
          if (vm.secondsLeft > 0) {
            vm.secondsLeft--;
          } else {
            stopCountdown();
            ToastService.error('Hết 10 phút giữ ghế! Vui lòng làm mới sơ đồ ghế để đặt lại.', 'Hết thời gian giữ ghế');
          }
        }, 1000);
      }

      function stopCountdown() {
        if (timerPromise) {
          $interval.cancel(timerPromise);
          timerPromise = null;
        }
      }

      vm.formattedCountdown = function () {
        var mins = Math.floor(vm.secondsLeft / 60);
        var secs = vm.secondsLeft % 60;
        return (mins < 10 ? '0' : '') + mins + ':' + (secs < 10 ? '0' : '') + secs;
      };

      vm.holdSeats = function () {
        var user = AuthService.getCurrentUser();
        if (!user) {
          ToastService.info('Vui lòng đăng nhập tài khoản Customer, Staff hoặc Admin để giữ ghế.');
          $location.path('/login');
          return;
        }
        if (!vm.canBook()) {
          ToastService.error('Vai trò Manager không có quyền đặt vé (chỉ Admin, Staff, Customer).', '403 Phân quyền RBAC');
          return;
        }
        if (vm.selectedSeats.length === 0) return;

        vm.holding = true;
        var payload = {
          userId: user.userId || 0,
          showtimeId: vm.showtimeId,
          seatIds: vm.selectedSeats.map(function (s) { return s.seatId; })
        };

        CinemaApiService.holdSeats(payload).then(function (res) {
          vm.holding = false;
          var resId = res && (res.reservationId || res.ReservationId);
          vm.holdResult = {
            reservationId: resId,
            seatCodes: vm.selectedSeats.map(function (s) { return s.seatCode; }),
            seatIds: vm.selectedSeats.map(function (s) { return s.seatId; }),
            totalAmount: vm.totalSelectedPrice()
          };
          vm.paymentForm.transactionId = generateTxnId();
          vm.paymentDone = false;
          startCountdown(600);

          CinemaApiService.saveLocalHistory({
            reservationId: resId,
            showtimeId: vm.showtimeId,
            movieTitle: (vm.showtime && vm.showtime.movieTitle) || ('Suất #' + vm.showtimeId),
            auditoriumName: (vm.showtime && vm.showtime.auditoriumName) || '',
            startTime: vm.showtime && vm.showtime.startTime,
            seats: vm.holdResult.seatCodes.join(', '),
            totalAmount: vm.holdResult.totalAmount,
            status: 'Holding',
            createdAt: new Date().toISOString()
          });

          ToastService.success('Giữ ghế thành công trong 10 phút! Vui lòng hoàn tất thanh toán.', 'Đã khóa ghế (UPDLOCK)');
          vm.loadSeatMap();
        }, function (err) {
          vm.holding = false;
          ErrorHelper.parse(err, 'Không thể giữ ghế đã chọn.').then(function (msg) {
            ToastService.error(msg, 'Giữ ghế thất bại');
            vm.loadSeatMap();
          });
        });
      };

      vm.confirmPayment = function () {
        if (!vm.holdResult || !vm.holdResult.reservationId) return;
        vm.paying = true;
        var payload = {
          reservationId: vm.holdResult.reservationId,
          paymentMethod: vm.paymentForm.paymentMethod,
          transactionId: vm.paymentForm.transactionId || generateTxnId()
        };

        CinemaApiService.confirmPayment(payload).then(function () {
          vm.paying = false;
          vm.paymentDone = true;
          stopCountdown();
          CinemaApiService.updateLocalHistory(vm.holdResult.reservationId, {
            status: 'Paid',
            paymentMethod: payload.paymentMethod,
            transactionId: payload.transactionId
          });
          ToastService.success('Thanh toán thành công & đã sinh mã QR! Bạn có thể tải vé PDF ngay.', 'Thanh toán hoàn tất');
          vm.loadSeatMap();
        }, function (err) {
          vm.paying = false;
          ErrorHelper.parse(err, 'Thanh toán thất bại.').then(function (msg) {
            ToastService.error(msg, 'Lỗi thanh toán');
          });
        });
      };

      vm.downloadPdf = function () {
        if (!vm.holdResult || !vm.holdResult.reservationId) return;
        vm.downloadingPdf = true;
        CinemaApiService.downloadTicketPdf(vm.holdResult.reservationId).then(function (info) {
          vm.downloadingPdf = false;
          ToastService.success('Đã tải xuống ' + info.filename + ' (' + Math.round(info.size / 1024) + ' KB).', 'Xuất vé PDF thành công');
        }, function (err) {
          vm.downloadingPdf = false;
          ErrorHelper.parse(err, 'Không thể xuất file PDF.').then(function (msg) {
            ToastService.error(msg);
          });
        });
      };

      vm.startNewBooking = function () {
        stopCountdown();
        vm.holdResult = null;
        vm.paymentDone = false;
        vm.selectedSeats = [];
        vm.loadSeatMap();
      };

      $scope.$on('$destroy', stopCountdown);

      vm.loadShowtimeMeta();
      vm.loadSeatMap();
    }
  ]);
})();
