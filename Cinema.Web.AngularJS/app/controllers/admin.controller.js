(function () {
  'use strict';

  var app = angular.module('cinemaApp');

  function toLocalIsoDateTime(d) {
    if (!d) return null;
    var dt = d instanceof Date ? d : new Date(d);
    if (isNaN(dt.getTime())) return null;
    var pad = function (n) { return n < 10 ? '0' + n : '' + n; };
    return dt.getFullYear() + '-' + pad(dt.getMonth() + 1) + '-' + pad(dt.getDate()) +
           'T' + pad(dt.getHours()) + ':' + pad(dt.getMinutes()) + ':00';
  }

  function toLocalIsoDate(d) {
    if (!d) return null;
    var dt = d instanceof Date ? d : new Date(d);
    if (isNaN(dt.getTime())) return null;
    var pad = function (n) { return n < 10 ? '0' + n : '' + n; };
    return dt.getFullYear() + '-' + pad(dt.getMonth() + 1) + '-' + pad(dt.getDate());
  }

  function parseDateForInput(val) {
    if (!val) return null;
    var dt = new Date(val);
    if (isNaN(dt.getTime())) return null;
    dt.setSeconds(0, 0);
    return dt;
  }

  /* ========================================================================
     1. ADMIN MOVIES CONTROLLER (Admin: CRUD | Manager: Create/Update)
     ======================================================================== */
  app.controller('AdminMoviesController', [
    'CinemaApiService', 'AuthService', 'ToastService', 'ErrorHelper',
    function (CinemaApiService, AuthService, ToastService, ErrorHelper) {
      var vm = this;

      vm.isAdmin = AuthService.hasAnyRole(['Admin']);
      vm.movies = [];
      vm.loading = true;
      vm.saving = false;
      vm.showModal = false;
      vm.isEdit = false;
      vm.keyword = '';
      vm.genres = ['Action', 'Sci-Fi', 'Drama', 'Romance', 'Horror', 'Animation'];
      vm.ratings = ['P', 'K', 'T13', 'T16', 'T18', 'C13', 'C16', 'C18'];
      vm.statuses = ['Showing', 'ComingSoon', 'Ended'];
      vm.form = {};

      vm.posterFor = function (movie) {
        return CinemaApiService.resolvePoster(movie);
      };

      vm.fallbackPosterFor = function (movie) {
        return CinemaApiService.fallbackPoster(movie);
      };

      vm.load = function () {
        vm.loading = true;
        var params = { page: 1, pageSize: 50, sortBy: 'Title', sortDir: 'ASC' };
        if (vm.keyword && vm.keyword.trim()) params.keyword = vm.keyword.trim();
        CinemaApiService.getMovies(params).then(function (data) {
          vm.movies = Array.isArray(data) ? data : [];
          vm.loading = false;
        }, function (err) {
          vm.loading = false;
          ErrorHelper.parse(err, 'Không tải được danh sách phim.').then(ToastService.error);
        });
      };

      vm.openCreate = function () {
        vm.isEdit = false;
        vm.form = {
          title: '',
          genre: 'Action',
          duration: 120,
          rating: 'C13',
          language: 'Tiếng Việt',
          releaseDateObj: new Date(),
          posterUrl: '',
          status: 'Showing'
        };
        vm.showModal = true;
      };

      vm.openEdit = function (m) {
        vm.isEdit = true;
        vm.form = {
          id: m.id,
          title: m.title,
          genre: m.genre || 'Action',
          duration: m.duration || 120,
          rating: m.rating || 'P',
          language: m.language || 'Tiếng Việt',
          releaseDateObj: parseDateForInput(m.releaseDate),
          posterUrl: m.posterUrl || '',
          status: m.status || 'Showing'
        };
        vm.showModal = true;
      };

      vm.closeModal = function () {
        vm.showModal = false;
      };

      vm.save = function () {
        vm.saving = true;
        var payload = {
          title: vm.form.title.trim(),
          genre: vm.form.genre,
          duration: Number(vm.form.duration),
          rating: vm.form.rating,
          language: vm.form.language || 'Tiếng Việt',
          releaseDate: toLocalIsoDate(vm.form.releaseDateObj),
          posterUrl: vm.form.posterUrl ? vm.form.posterUrl.trim() : '',
          status: vm.form.status
        };

        var req = vm.isEdit
          ? CinemaApiService.updateMovie(vm.form.id, angular.extend({ id: vm.form.id }, payload))
          : CinemaApiService.createMovie(payload);

        req.then(function () {
          vm.saving = false;
          vm.showModal = false;
          ToastService.success(vm.isEdit ? 'Đã cập nhật phim (cache đã tự xóa).' : 'Đã thêm phim mới thành công.');
          vm.load();
        }, function (err) {
          vm.saving = false;
          ErrorHelper.parse(err, 'Lưu phim thất bại.').then(ToastService.error);
        });
      };

      vm.remove = function (m) {
        if (!window.confirm('Xác nhận xóa mềm phim "' + m.title + '"?')) return;
        CinemaApiService.deleteMovie(m.id).then(function () {
          ToastService.success('Đã xóa phim "' + m.title + '".');
          vm.load();
        }, function (err) {
          ErrorHelper.parse(err, 'Xóa phim thất bại.').then(ToastService.error);
        });
      };

      vm.load();
    }
  ]);

  /* ========================================================================
     2. ADMIN ROOMS CONTROLLER (Admin: CRUD | Manager: Create/Update)
     ======================================================================== */
  app.controller('AdminRoomsController', [
    'CinemaApiService', 'AuthService', 'ToastService', 'ErrorHelper',
    function (CinemaApiService, AuthService, ToastService, ErrorHelper) {
      var vm = this;

      vm.isAdmin = AuthService.hasAnyRole(['Admin']);
      vm.rooms = [];
      vm.loading = true;
      vm.saving = false;
      vm.showModal = false;
      vm.isEdit = false;
      vm.statuses = ['Active', 'Maintenance', 'Inactive'];
      vm.form = {};

      vm.load = function () {
        vm.loading = true;
        CinemaApiService.getRooms().then(function (data) {
          vm.rooms = Array.isArray(data) ? data : [];
          vm.loading = false;
        }, function (err) {
          vm.loading = false;
          ErrorHelper.parse(err, 'Không tải được danh sách phòng chiếu.').then(ToastService.error);
        });
      };

      vm.openCreate = function () {
        vm.isEdit = false;
        vm.form = { name: '', totalSeats: 100, status: 'Active' };
        vm.showModal = true;
      };

      vm.openEdit = function (r) {
        vm.isEdit = true;
        vm.form = { id: r.id, name: r.name, totalSeats: r.totalSeats, status: r.status || 'Active' };
        vm.showModal = true;
      };

      vm.closeModal = function () { vm.showModal = false; };

      vm.save = function () {
        vm.saving = true;
        var payload = {
          name: vm.form.name.trim(),
          totalSeats: Number(vm.form.totalSeats),
          status: vm.form.status
        };
        var req = vm.isEdit
          ? CinemaApiService.updateRoom(vm.form.id, angular.extend({ id: vm.form.id }, payload))
          : CinemaApiService.createRoom(payload);

        req.then(function () {
          vm.saving = false;
          vm.showModal = false;
          ToastService.success(vm.isEdit ? 'Đã cập nhật phòng chiếu.' : 'Đã thêm phòng chiếu mới.');
          vm.load();
        }, function (err) {
          vm.saving = false;
          ErrorHelper.parse(err, 'Lưu phòng chiếu thất bại.').then(ToastService.error);
        });
      };

      vm.remove = function (r) {
        if (!window.confirm('Xác nhận xóa mềm phòng "' + r.name + '"?')) return;
        CinemaApiService.deleteRoom(r.id).then(function () {
          ToastService.success('Đã xóa phòng chiếu "' + r.name + '".');
          vm.load();
        }, function (err) {
          ErrorHelper.parse(err, 'Xóa phòng chiếu thất bại.').then(ToastService.error);
        });
      };

      vm.load();
    }
  ]);

  /* ========================================================================
     3. ADMIN SHOWTIMES CONTROLLER (Admin, Manager: CRUD + NoOverlap Trigger)
     ======================================================================== */
  app.controller('AdminShowtimesController', [
    '$q', 'CinemaApiService', 'ToastService', 'ErrorHelper',
    function ($q, CinemaApiService, ToastService, ErrorHelper) {
      var vm = this;

      vm.showtimes = [];
      vm.movies = [];
      vm.rooms = [];
      vm.filterMovieId = '';
      vm.loading = true;
      vm.saving = false;
      vm.showModal = false;
      vm.isEdit = false;
      vm.modalError = '';
      vm.statuses = ['Open', 'Scheduled', 'Closed', 'Cancelled'];
      vm.form = {};

      vm.loadAll = function () {
        vm.loading = true;
        var movieFilter = vm.filterMovieId ? Number(vm.filterMovieId) : null;
        $q.all([
          CinemaApiService.getShowtimes(movieFilter),
          CinemaApiService.getMovies({ page: 1, pageSize: 100 }),
          CinemaApiService.getRooms()
        ]).then(function (results) {
          vm.showtimes = Array.isArray(results[0]) ? results[0] : [];
          vm.movies = Array.isArray(results[1]) ? results[1] : [];
          vm.rooms = Array.isArray(results[2]) ? results[2] : [];
          vm.loading = false;
        }, function (err) {
          vm.loading = false;
          ErrorHelper.parse(err, 'Không tải được dữ liệu suất chiếu.').then(ToastService.error);
        });
      };

      vm.loadShowtimesOnly = function () {
        vm.loading = true;
        var movieFilter = vm.filterMovieId ? Number(vm.filterMovieId) : null;
        CinemaApiService.getShowtimes(movieFilter).then(function (data) {
          vm.showtimes = Array.isArray(data) ? data : [];
          vm.loading = false;
        }, function (err) {
          vm.loading = false;
          ErrorHelper.parse(err, 'Không tải được danh sách suất chiếu.').then(ToastService.error);
        });
      };

      vm.autoCalcEndTime = function () {
        if (!vm.form.startTimeObj || !vm.form.movieId) return;
        var duration = 120;
        for (var i = 0; i < vm.movies.length; i++) {
          if (Number(vm.movies[i].id) === Number(vm.form.movieId)) {
            duration = Number(vm.movies[i].duration) || 120;
            break;
          }
        }
        var end = new Date(vm.form.startTimeObj.getTime() + (duration + 15) * 60000);
        end.setSeconds(0, 0);
        vm.form.endTimeObj = end;
      };

      vm.openCreate = function () {
        vm.isEdit = false;
        vm.modalError = '';
        var tomorrow = new Date(Date.now() + 24 * 3600 * 1000);
        tomorrow.setHours(19, 0, 0, 0);
        vm.form = {
          movieId: vm.movies.length ? String(vm.movies[0].id) : '',
          auditoriumId: vm.rooms.length ? String(vm.rooms[0].id) : '',
          startTimeObj: tomorrow,
          endTimeObj: null,
          basePrice: 90000,
          status: 'Open'
        };
        vm.autoCalcEndTime();
        vm.showModal = true;
      };

      vm.openEdit = function (s) {
        vm.isEdit = true;
        vm.modalError = '';
        vm.form = {
          id: s.id,
          movieId: String(s.movieId),
          auditoriumId: String(s.auditoriumId),
          startTimeObj: parseDateForInput(s.startTime),
          endTimeObj: parseDateForInput(s.endTime),
          basePrice: Number(s.basePrice) || 90000,
          status: s.status || 'Open'
        };
        vm.showModal = true;
      };

      vm.closeModal = function () { vm.showModal = false; };

      vm.save = function () {
        vm.saving = true;
        vm.modalError = '';
        var payload = {
          movieId: Number(vm.form.movieId),
          auditoriumId: Number(vm.form.auditoriumId),
          startTime: toLocalIsoDateTime(vm.form.startTimeObj),
          endTime: toLocalIsoDateTime(vm.form.endTimeObj),
          basePrice: Number(vm.form.basePrice)
        };

        var req = vm.isEdit
          ? CinemaApiService.updateShowtime(vm.form.id, angular.extend({ id: vm.form.id, status: vm.form.status }, payload))
          : CinemaApiService.createShowtime(payload);

        req.then(function () {
          vm.saving = false;
          vm.showModal = false;
          ToastService.success(vm.isEdit ? 'Đã cập nhật suất chiếu.' : 'Đã lên lịch suất chiếu mới.');
          vm.loadShowtimesOnly();
        }, function (err) {
          vm.saving = false;
          ErrorHelper.parse(err, 'Không thể lưu suất chiếu (có thể bị trùng giờ phòng chiếu).').then(function (msg) {
            vm.modalError = msg;
            ToastService.error(msg);
          });
        });
      };

      vm.remove = function (s) {
        if (!window.confirm('Xác nhận hủy suất chiếu #' + s.id + ' (' + (s.movieTitle || '') + ')?')) return;
        CinemaApiService.deleteShowtime(s.id).then(function () {
          ToastService.success('Đã hủy suất chiếu #' + s.id + '.');
          vm.loadShowtimesOnly();
        }, function (err) {
          ErrorHelper.parse(err, 'Hủy suất chiếu thất bại.').then(ToastService.error);
        });
      };

      vm.loadAll();
    }
  ]);

  /* ========================================================================
     4. ADMIN REPORTS CONTROLLER (Chart.js + EPPlus .xlsx Export)
     ======================================================================== */
  app.controller('AdminReportsController', [
    '$q', '$timeout', '$scope', 'CinemaApiService', 'ToastService', 'ErrorHelper',
    function ($q, $timeout, $scope, CinemaApiService, ToastService, ErrorHelper) {
      var vm = this;

      vm.loading = true;
      vm.exporting = false;
      vm.byMovie = [];
      vm.byShowtime = [];
      vm.activeTab = 'movies';
      vm.kpi = { totalRevenue: 0, totalTickets: 0, movieCount: 0, avgOccupancy: 0 };

      var chartInstance = null;

      function destroyChart() {
        if (chartInstance) {
          chartInstance.destroy();
          chartInstance = null;
        }
      }

      function renderChart() {
        destroyChart();
        var canvas = document.getElementById('revenueMovieChart');
        if (!canvas || typeof Chart === 'undefined' || vm.byMovie.length === 0) return;

        var top = vm.byMovie.slice().sort(function (a, b) {
          return (b.totalRevenue || 0) - (a.totalRevenue || 0);
        }).slice(0, 12);

        chartInstance = new Chart(canvas.getContext('2d'), {
          type: 'bar',
          data: {
            labels: top.map(function (m) { return m.title; }),
            datasets: [
              {
                label: 'Doanh thu (VNĐ)',
                data: top.map(function (m) { return Number(m.totalRevenue) || 0; }),
                backgroundColor: 'rgba(245, 196, 81, 0.82)',
                borderColor: '#F5C451',
                borderWidth: 1,
                borderRadius: 6,
                yAxisID: 'y'
              },
              {
                label: 'Số vé đã bán',
                data: top.map(function (m) { return Number(m.totalTicketsSold) || 0; }),
                backgroundColor: 'rgba(225, 29, 72, 0.82)',
                borderColor: '#F43F5E',
                borderWidth: 1,
                borderRadius: 6,
                yAxisID: 'y1'
              }
            ]
          },
          options: {
            responsive: true,
            maintainAspectRatio: false,
            interaction: { mode: 'index', intersect: false },
            plugins: {
              legend: {
                labels: { color: '#CBD5E1', font: { family: "'Be Vietnam Pro', sans-serif", size: 12 } }
              },
              tooltip: {
                backgroundColor: '#14162B',
                borderColor: 'rgba(245, 196, 81, 0.45)',
                borderWidth: 1,
                titleColor: '#F8FAFC',
                bodyColor: '#CBD5E1'
              }
            },
            scales: {
              x: {
                ticks: { color: '#94A3B8', font: { family: "'Be Vietnam Pro', sans-serif", size: 11 } },
                grid: { color: 'rgba(148, 163, 184, 0.08)' }
              },
              y: {
                type: 'linear',
                position: 'left',
                ticks: {
                  color: '#F5C451',
                  callback: function (v) { return (v / 1000000).toFixed(1) + 'tr'; }
                },
                grid: { color: 'rgba(148, 163, 184, 0.1)' }
              },
              y1: {
                type: 'linear',
                position: 'right',
                ticks: { color: '#FDA4AF' },
                grid: { drawOnChartArea: false }
              }
            }
          }
        });
      }

      vm.load = function () {
        vm.loading = true;
        $q.all([
          CinemaApiService.getRevenueByMovie(),
          CinemaApiService.getRevenueByShowtime()
        ]).then(function (res) {
          vm.byMovie = Array.isArray(res[0]) ? res[0] : [];
          vm.byShowtime = Array.isArray(res[1]) ? res[1] : [];

          var totalRev = 0;
          var totalTix = 0;
          vm.byMovie.forEach(function (m) {
            totalRev += Number(m.totalRevenue) || 0;
            totalTix += Number(m.totalTicketsSold) || 0;
          });

          var sumOcc = 0;
          var validShowtimes = 0;
          vm.byShowtime.forEach(function (s) {
            if (s.capacity > 0) {
              sumOcc += (Number(s.totalTicketsSold) || 0) / s.capacity;
              validShowtimes++;
            }
          });

          vm.kpi = {
            totalRevenue: totalRev,
            totalTickets: totalTix,
            movieCount: vm.byMovie.length,
            avgOccupancy: validShowtimes > 0 ? Math.round((sumOcc / validShowtimes) * 100) : 0
          };

          vm.loading = false;
          $timeout(renderChart, 60);
        }, function (err) {
          vm.loading = false;
          ErrorHelper.parse(err, 'Không tải được dữ liệu báo cáo doanh thu.').then(ToastService.error);
        });
      };

      vm.occupancyPercent = function (s) {
        if (!s || !s.capacity) return 0;
        return Math.min(100, Math.round(((Number(s.totalTicketsSold) || 0) / s.capacity) * 100));
      };

      vm.exportExcel = function () {
        vm.exporting = true;
        CinemaApiService.downloadRevenueExcel().then(function (info) {
          vm.exporting = false;
          ToastService.success('Đã xuất báo cáo ' + info.filename + ' (' + Math.round(info.size / 1024) + ' KB — 2 sheets EPPlus).', 'Xuất Excel thành công');
        }, function (err) {
          vm.exporting = false;
          ErrorHelper.parse(err, 'Xuất Excel thất bại.').then(ToastService.error);
        });
      };

      $scope.$on('$destroy', destroyChart);
      vm.load();
    }
  ]);

  /* ========================================================================
     5. ADMIN USERS CONTROLLER (Admin Only: Users + Roles)
     ======================================================================== */
  app.controller('AdminUsersController', [
    '$q', 'CinemaApiService', 'ToastService', 'ErrorHelper',
    function ($q, CinemaApiService, ToastService, ErrorHelper) {
      var vm = this;

      vm.users = [];
      vm.roles = [];
      vm.loading = true;
      vm.saving = false;
      vm.showModal = false;
      vm.isEdit = false;
      vm.form = {};
      vm.filters = { keyword: '', roleId: '', page: 1, pageSize: 15 };
      vm.activeOptions = [
        { val: true, label: 'Hoạt động' },
        { val: false, label: 'Đã khóa' }
      ];

      vm.loadInit = function () {
        vm.loading = true;
        $q.all([
          CinemaApiService.getRoles(),
          CinemaApiService.getUsers({ page: vm.filters.page, pageSize: vm.filters.pageSize })
        ]).then(function (res) {
          vm.roles = Array.isArray(res[0]) ? res[0] : [];
          vm.users = Array.isArray(res[1]) ? res[1] : [];
          vm.loading = false;
        }, function (err) {
          vm.loading = false;
          ErrorHelper.parse(err, 'Không tải được danh sách người dùng / vai trò.').then(ToastService.error);
        });
      };

      vm.loadUsers = function (resetPage) {
        if (resetPage) vm.filters.page = 1;
        vm.loading = true;
        var params = { page: vm.filters.page, pageSize: vm.filters.pageSize };
        if (vm.filters.keyword && vm.filters.keyword.trim()) params.keyword = vm.filters.keyword.trim();
        if (vm.filters.roleId) params.roleId = Number(vm.filters.roleId);

        CinemaApiService.getUsers(params).then(function (data) {
          vm.users = Array.isArray(data) ? data : [];
          vm.loading = false;
        }, function (err) {
          vm.loading = false;
          ErrorHelper.parse(err, 'Không tải được danh sách người dùng.').then(ToastService.error);
        });
      };

      vm.prevPage = function () {
        if (vm.filters.page > 1) { vm.filters.page--; vm.loadUsers(false); }
      };

      vm.nextPage = function () {
        if (vm.users.length >= vm.filters.pageSize) { vm.filters.page++; vm.loadUsers(false); }
      };

      vm.openCreate = function () {
        vm.isEdit = false;
        vm.form = { fullName: '', email: '', password: '', phone: '', roleId: '4' };
        vm.showModal = true;
      };

      vm.openEdit = function (u) {
        vm.isEdit = true;
        vm.form = {
          id: u.id,
          fullName: u.fullName,
          email: u.email,
          phone: u.phone || '',
          roleId: String(u.roleId),
          isActive: u.isActive
        };
        vm.showModal = true;
      };

      vm.closeModal = function () { vm.showModal = false; };

      vm.save = function () {
        vm.saving = true;
        var req;
        if (vm.isEdit) {
          req = CinemaApiService.updateUser(vm.form.id, {
            id: vm.form.id,
            fullName: vm.form.fullName.trim(),
            phone: vm.form.phone || '',
            roleId: Number(vm.form.roleId),
            isActive: !!vm.form.isActive
          });
        } else {
          req = CinemaApiService.createUser({
            fullName: vm.form.fullName.trim(),
            email: vm.form.email.trim(),
            password: vm.form.password,
            phone: vm.form.phone || '',
            roleId: Number(vm.form.roleId)
          });
        }

        req.then(function () {
          vm.saving = false;
          vm.showModal = false;
          ToastService.success(vm.isEdit ? 'Đã cập nhật người dùng.' : 'Đã thêm người dùng mới.');
          vm.loadUsers(false);
        }, function (err) {
          vm.saving = false;
          ErrorHelper.parse(err, 'Lưu người dùng thất bại.').then(ToastService.error);
        });
      };

      vm.remove = function (u) {
        if (!window.confirm('Xác nhận xóa mềm tài khoản "' + u.email + '"?')) return;
        CinemaApiService.deleteUser(u.id).then(function () {
          ToastService.success('Đã xóa mềm tài khoản ' + u.email);
          vm.loadUsers(false);
        }, function (err) {
          ErrorHelper.parse(err, 'Xóa người dùng thất bại.').then(ToastService.error);
        });
      };

      vm.loadInit();
    }
  ]);
})();
