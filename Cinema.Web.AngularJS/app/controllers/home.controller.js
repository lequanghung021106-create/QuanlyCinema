(function () {
  'use strict';

  angular.module('cinemaApp').controller('HomeController', [
    '$location', '$timeout', 'CinemaApiService', 'ToastService', 'ErrorHelper',
    function ($location, $timeout, CinemaApiService, ToastService, ErrorHelper) {
      var vm = this;

      vm.loading = true;
      vm.error = '';
      vm.movies = [];
      vm.totalRows = 0;
      vm.roomCount = 0;

      vm.filters = {
        keyword: '',
        genre: '',
        rating: '',
        sortBy: 'Title',
        sortDir: 'ASC',
        page: 1,
        pageSize: 8
      };

      vm.genres = ['Action', 'Sci-Fi', 'Drama', 'Romance', 'Horror', 'Animation'];
      vm.ratings = ['P', 'K', 'T13', 'T16', 'T18', 'C13', 'C16', 'C18'];

      vm.selectedMovie = null;
      vm.showtimes = [];
      vm.visibleShowtimes = [];
      vm.loadingShowtimes = false;
      vm.selectedDateKey = 'ALL';
      vm.dateTabs = [];

      vm.scrollToCatalog = function () {
        var el = document.getElementById('movie-catalog');
        if (el) el.scrollIntoView({ behavior: 'smooth', block: 'start' });
      };

      vm.loadMovies = function (resetPage) {
        if (resetPage) vm.filters.page = 1;
        vm.loading = true;
        vm.error = '';

        var params = {
          sortBy: vm.filters.sortBy,
          sortDir: vm.filters.sortDir,
          page: vm.filters.page,
          pageSize: vm.filters.pageSize
        };
        if (vm.filters.keyword && vm.filters.keyword.trim()) params.keyword = vm.filters.keyword.trim();
        if (vm.filters.genre) params.genre = vm.filters.genre;
        if (vm.filters.rating) params.rating = vm.filters.rating;

        CinemaApiService.getMovies(params).then(function (data) {
          vm.movies = Array.isArray(data) ? data : [];
          vm.totalRows = vm.movies.length > 0 ? (vm.movies[0].totalRows || vm.movies.length) : 0;
          vm.loading = false;
        }, function (err) {
          vm.loading = false;
          ErrorHelper.parse(err, 'Không tải được danh sách phim.').then(function (msg) {
            vm.error = msg;
          });
        });
      };

      vm.resetFilters = function () {
        vm.filters = {
          keyword: '',
          genre: '',
          rating: '',
          sortBy: 'Title',
          sortDir: 'ASC',
          page: 1,
          pageSize: 8
        };
        vm.loadMovies(true);
      };

      vm.totalPages = function () {
        return Math.max(1, Math.ceil((vm.totalRows || 0) / vm.filters.pageSize));
      };

      vm.prevPage = function () {
        if (vm.filters.page > 1) {
          vm.filters.page--;
          vm.loadMovies(false);
        }
      };

      vm.nextPage = function () {
        if (vm.filters.page < vm.totalPages()) {
          vm.filters.page++;
          vm.loadMovies(false);
        }
      };

      vm.movieMonogram = function (title) {
        if (!title) return 'CB';
        var words = title.trim().split(/\s+/);
        if (words.length === 1) return words[0].substring(0, 2).toUpperCase();
        return (words[0].charAt(0) + words[1].charAt(0)).toUpperCase();
      };

      vm.posterFor = function (movie) {
        return CinemaApiService.resolvePoster(movie);
      };

      vm.fallbackPosterFor = function (movie) {
        return CinemaApiService.fallbackPoster(movie);
      };

      vm.statusLabel = function (status) {
        if (status === 'Showing') return 'Đang chiếu';
        if (status === 'ComingSoon') return 'Sắp chiếu';
        if (status === 'Ended') return 'Ngừng chiếu';
        return status || 'Đang chiếu';
      };

      vm.selectMovie = function (movie) {
        vm.selectedMovie = movie;
        vm.loadingShowtimes = true;
        vm.showtimes = [];
        vm.dateTabs = [];
        vm.selectedDateKey = 'ALL';

        CinemaApiService.getShowtimes(movie.id).then(function (data) {
          vm.showtimes = (Array.isArray(data) ? data : []).filter(function (s) {
            return s.status !== 'Cancelled' && s.status !== 'Closed';
          });

          var map = {};
          vm.showtimes.forEach(function (s) {
            var key = (s.startTime || '').slice(0, 10);
            if (key && !map[key]) {
              map[key] = true;
              vm.dateTabs.push(key);
            }
          });
          vm.dateTabs.sort();
          vm.setDateFilter('ALL');
          vm.loadingShowtimes = false;

          $timeout(function () {
            var el = document.getElementById('showtime-section');
            if (el) el.scrollIntoView({ behavior: 'smooth', block: 'start' });
          }, 80);
        }, function (err) {
          vm.loadingShowtimes = false;
          ErrorHelper.parse(err, 'Không tải được lịch chiếu.').then(function (msg) {
            ToastService.error(msg);
          });
        });
      };

      vm.setDateFilter = function (dateKey) {
        vm.selectedDateKey = dateKey;
        if (dateKey === 'ALL') {
          vm.visibleShowtimes = vm.showtimes;
        } else {
          vm.visibleShowtimes = vm.showtimes.filter(function (s) {
            return (s.startTime || '').slice(0, 10) === dateKey;
          });
        }
      };

      vm.closeShowtimes = function () {
        vm.selectedMovie = null;
        vm.showtimes = [];
        vm.visibleShowtimes = [];
      };

      vm.goBooking = function (showtime) {
        $location.path('/booking/' + showtime.id);
      };

      /* Initial loads */
      vm.loadMovies(false);
      CinemaApiService.getRooms().then(function (rooms) {
        vm.roomCount = Array.isArray(rooms) ? rooms.length : 0;
      });
    }
  ]);
})();
