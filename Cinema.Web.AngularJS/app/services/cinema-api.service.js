(function () {
  'use strict';

  angular.module('cinemaApp').factory('CinemaApiService', ['$http', 'ConfigService', function ($http, ConfigService) {
    var HISTORY_KEY = 'cinema_booking_history_v1';

    function triggerBlobDownload(blob, fallbackFilename, headersFn) {
      var filename = fallbackFilename;
      try {
        var disposition = headersFn ? headersFn('content-disposition') : null;
        if (disposition) {
          var utfMatch = /filename\*=UTF-8''([^;]+)/i.exec(disposition);
          var asciiMatch = /filename="?([^";]+)"?/i.exec(disposition);
          if (utfMatch && utfMatch[1]) filename = decodeURIComponent(utfMatch[1]);
          else if (asciiMatch && asciiMatch[1]) filename = asciiMatch[1];
        }
      } catch (e) { /* keep fallback */ }

      var blobUrl = URL.createObjectURL(blob);
      var a = document.createElement('a');
      a.href = blobUrl;
      a.download = filename;
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      setTimeout(function () { URL.revokeObjectURL(blobUrl); }, 2000);
      return filename;
    }

    function getHistory() {
      try {
        return JSON.parse(localStorage.getItem(HISTORY_KEY) || '[]');
      } catch (e) {
        return [];
      }
    }

    function saveHistoryItem(item) {
      var list = getHistory();
      list.unshift(item);
      if (list.length > 25) list = list.slice(0, 25);
      localStorage.setItem(HISTORY_KEY, JSON.stringify(list));
      return list;
    }

    function updateHistoryStatus(reservationId, patch) {
      var list = getHistory();
      for (var i = 0; i < list.length; i++) {
        if (list[i].reservationId === reservationId) {
          angular.extend(list[i], patch);
          break;
        }
      }
      localStorage.setItem(HISTORY_KEY, JSON.stringify(list));
      return list;
    }

    var POSTER_BY_TITLE = {
      'lat mat 7':       { primary: 'assets/posters/poster-01-lat-mat-7.jpg',       fallback: 'assets/posters/poster-01-lat-mat-7.jpg' },
      'mai':             { primary: 'assets/posters/poster-02-mai.jpg',             fallback: 'assets/posters/poster-02-mai.jpg' },
      'godzilla x kong': { primary: 'assets/posters/poster-03-godzilla-kong.jpg',   fallback: 'assets/posters/poster-03-godzilla-kong.jpg' },
      'dune 2':          { primary: 'assets/posters/poster-04-dune-2.jpg',          fallback: 'assets/posters/poster-04-dune-2.jpg' },
      'kung fu panda 4': { primary: 'https://image.tmdb.org/t/p/w500/kYgQzzjNis5jJalYtIHgrom0gOx.jpg', fallback: 'assets/posters/poster-05-kung-fu-panda-4.svg' },
      'exhuma':          { primary: 'assets/posters/poster-06-exhuma.jpg',          fallback: 'assets/posters/poster-06-exhuma.jpg' },
      'deadpool 3':      { primary: 'assets/posters/poster-07-deadpool-3.jpg',      fallback: 'assets/posters/poster-07-deadpool-3.jpg' },
      'inside out 2':    { primary: 'assets/posters/poster-08-inside-out-2.jpg',    fallback: 'assets/posters/poster-08-inside-out-2.jpg' },
      'venom 3':         { primary: 'assets/posters/poster-09-venom-3.jpg',         fallback: 'assets/posters/poster-09-venom-3.jpg' },
      'avenger 5':       { primary: 'assets/posters/poster-10-avenger-5.jpg',       fallback: 'assets/posters/poster-10-avenger-5.jpg' },
      'spider-man 4':    { primary: 'assets/posters/poster-11-spider-man-4.jpg',    fallback: 'assets/posters/poster-11-spider-man-4.jpg' },
      'bo gia':          { primary: 'https://upload.wikimedia.org/wikipedia/en/1/16/Dad%2C_I%27m_Sorry_poster.jpg', fallback: 'assets/posters/poster-12-bo-gia.svg' },
      'nha ba nu':       { primary: 'https://image.tmdb.org/t/p/w500/tWtWQ0GTmmBGcRrXeBkSWBA2IfT.jpg', fallback: 'assets/posters/poster-13-nha-ba-nu.svg' },
      'mat biec':        { primary: 'https://upload.wikimedia.org/wikipedia/en/d/db/Dreamy_Eyes_%28film%29.jpg', fallback: 'assets/posters/poster-14-mat-biec.svg' },
      'quat mo trung ma':{ primary: 'assets/posters/poster-15-quat-mo-trung-ma.jpg',fallback: 'assets/posters/poster-15-quat-mo-trung-ma.jpg' }
    };

    var POSTER_BY_GENRE = {
      'Action':    'assets/posters/poster-03-godzilla-kong.jpg',
      'Sci-Fi':    'assets/posters/poster-04-dune-2.jpg',
      'Drama':     'assets/posters/poster-01-lat-mat-7.jpg',
      'Romance':   'assets/posters/poster-02-mai.jpg',
      'Horror':    'assets/posters/poster-06-exhuma.jpg',
      'Animation': 'assets/posters/poster-08-inside-out-2.jpg'
    };

    function normalizeKey(str) {
      if (!str) return '';
      return String(str)
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '')
        .replace(/đ/g, 'd')
        .replace(/Đ/g, 'd')
        .toLowerCase()
        .trim();
    }

    function resolvePoster(movie) {
      if (!movie) return 'assets/posters/poster-04-dune-2.jpg';
      if (movie.posterUrl && String(movie.posterUrl).trim()) {
        return String(movie.posterUrl).trim();
      }
      var key = normalizeKey(movie.title || movie.movieTitle);
      if (POSTER_BY_TITLE[key]) return POSTER_BY_TITLE[key].primary;
      if (movie.genre && POSTER_BY_GENRE[movie.genre]) return POSTER_BY_GENRE[movie.genre];
      return 'assets/posters/poster-10-avenger-5.jpg';
    }

    function fallbackPoster(movie) {
      if (!movie) return 'assets/posters/poster-04-dune-2.jpg';
      var key = normalizeKey(movie.title || movie.movieTitle);
      if (POSTER_BY_TITLE[key]) return POSTER_BY_TITLE[key].fallback;
      if (movie.genre && POSTER_BY_GENRE[movie.genre]) return POSTER_BY_GENRE[movie.genre];
      return 'assets/posters/poster-10-avenger-5.jpg';
    }

    return {
      resolvePoster: resolvePoster,
      fallbackPoster: fallbackPoster,
      /* Health Check (No ApiKey, No JWT) */
      getHealth: function () {
        return $http.get(ConfigService.rootUrl('/health')).then(function (r) { return r.data; });
      },

      /* Phim */
      getMovies: function (params) {
        return $http.get(ConfigService.apiUrl('/phim'), { params: params || {} }).then(function (r) { return r.data; });
      },
      createMovie: function (payload) {
        return $http.post(ConfigService.apiUrl('/phim'), payload).then(function (r) { return r.data; });
      },
      updateMovie: function (id, payload) {
        return $http.put(ConfigService.apiUrl('/phim/' + id), payload).then(function (r) { return r.data; });
      },
      deleteMovie: function (id) {
        return $http.delete(ConfigService.apiUrl('/phim/' + id)).then(function (r) { return r.data; });
      },

      /* PhongChieu */
      getRooms: function () {
        return $http.get(ConfigService.apiUrl('/phongchieu')).then(function (r) { return r.data; });
      },
      createRoom: function (payload) {
        return $http.post(ConfigService.apiUrl('/phongchieu'), payload).then(function (r) { return r.data; });
      },
      updateRoom: function (id, payload) {
        return $http.put(ConfigService.apiUrl('/phongchieu/' + id), payload).then(function (r) { return r.data; });
      },
      deleteRoom: function (id) {
        return $http.delete(ConfigService.apiUrl('/phongchieu/' + id)).then(function (r) { return r.data; });
      },

      /* SuatChieu */
      getShowtimes: function (movieId) {
        var params = movieId ? { movieId: movieId } : {};
        return $http.get(ConfigService.apiUrl('/suatchieu'), { params: params }).then(function (r) { return r.data; });
      },
      getSeatMap: function (showtimeId) {
        return $http.get(ConfigService.apiUrl('/suatchieu/' + showtimeId + '/seat-map')).then(function (r) { return r.data; });
      },
      createShowtime: function (payload) {
        return $http.post(ConfigService.apiUrl('/suatchieu'), payload).then(function (r) { return r.data; });
      },
      updateShowtime: function (id, payload) {
        return $http.put(ConfigService.apiUrl('/suatchieu/' + id), payload).then(function (r) { return r.data; });
      },
      deleteShowtime: function (id) {
        return $http.delete(ConfigService.apiUrl('/suatchieu/' + id)).then(function (r) { return r.data; });
      },

      /* DatVe */
      holdSeats: function (payload) {
        return $http.post(ConfigService.apiUrl('/datve/hold-seats'), payload).then(function (r) { return r.data; });
      },
      changeSeat: function (payload) {
        return $http.post(ConfigService.apiUrl('/datve/change-seat'), payload).then(function (r) { return r.data; });
      },
      refundTicket: function (payload) {
        return $http.post(ConfigService.apiUrl('/datve/refund'), payload).then(function (r) { return r.data; });
      },

      /* HoaDon */
      confirmPayment: function (payload) {
        return $http.post(ConfigService.apiUrl('/hoadon/payment'), payload).then(function (r) { return r.data; });
      },
      checkInQr: function (qrCode) {
        return $http.post(ConfigService.apiUrl('/hoadon/check-in'), { qrCode: qrCode }).then(function (r) { return r.data; });
      },
      downloadTicketPdf: function (id) {
        return $http.get(ConfigService.apiUrl('/hoadon/' + encodeURIComponent(id) + '/export-pdf'), {
          responseType: 'blob'
        }).then(function (res) {
          var filename = triggerBlobDownload(res.data, 'Ve_HoaDon_' + id + '.pdf', res.headers);
          return { filename: filename, size: res.data.size };
        });
      },

      /* BaoCao */
      getRevenueByMovie: function () {
        return $http.get(ConfigService.apiUrl('/baocao/revenue-by-movie')).then(function (r) { return r.data; });
      },
      getRevenueByShowtime: function () {
        return $http.get(ConfigService.apiUrl('/baocao/by-showtime')).then(function (r) { return r.data; });
      },
      downloadRevenueExcel: function () {
        return $http.get(ConfigService.apiUrl('/baocao/export-excel'), {
          responseType: 'blob'
        }).then(function (res) {
          var stamp = new Date().toISOString().slice(0, 16).replace(/[-:T]/g, '');
          var filename = triggerBlobDownload(res.data, 'BaoCaoDoanhThu_' + stamp + '.xlsx', res.headers);
          return { filename: filename, size: res.data.size };
        });
      },

      /* NguoiDung & VaiTro */
      getUsers: function (params) {
        return $http.get(ConfigService.apiUrl('/nguoidung'), { params: params || {} }).then(function (r) { return r.data; });
      },
      createUser: function (payload) {
        return $http.post(ConfigService.apiUrl('/nguoidung'), payload).then(function (r) { return r.data; });
      },
      updateUser: function (id, payload) {
        return $http.put(ConfigService.apiUrl('/nguoidung/' + id), payload).then(function (r) { return r.data; });
      },
      deleteUser: function (id) {
        return $http.delete(ConfigService.apiUrl('/nguoidung/' + id)).then(function (r) { return r.data; });
      },
      getRoles: function () {
        return $http.get(ConfigService.apiUrl('/vaitro')).then(function (r) { return r.data; });
      },

      /* Client-side Booking History Helper */
      getLocalHistory: getHistory,
      saveLocalHistory: saveHistoryItem,
      updateLocalHistory: updateHistoryStatus
    };
  }]);
})();
