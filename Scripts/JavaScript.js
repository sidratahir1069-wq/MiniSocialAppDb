// Scroll to top
function scrollToTop() {
    window.scrollTo({ top: 0, behavior: 'smooth' });
}

// Image preview
function previewImage(input) {
    if (input.files && input.files[0]) {
        const reader = new FileReader();
        reader.onload = function (e) {
            document.getElementById('preview').src = e.target.result;
            document.getElementById('imagePreview').style.display = 'block';
        };
        reader.readAsDataURL(input.files[0]);
    }
}

function clearImage() {
    document.getElementById('imageUpload').value = '';
    document.getElementById('imagePreview').style.display = 'none';
}

// Toggle Like with animation
function toggleLike(postId) {
    $.ajax({
        url: '/Home/ToggleLike',
        type: 'POST',
        data: { postId: postId },
        success: function (data) {
            if (data.success) {
                var likeBtn = $('#like-btn-' + postId);
                var likeText = $('#like-text-' + postId);
                var likeCount = $('#like-count-' + postId);
                var svg = likeBtn.find('svg');

                if (data.liked) {
                    likeBtn.addClass('liked');
                    likeText.text('Liked');
                    svg.attr('fill', 'currentColor');
                } else {
                    likeBtn.removeClass('liked');
                    likeText.text('Like');
                    svg.attr('fill', 'none');
                }

                likeCount.html('❤️ ' + data.likeCount + ' likes');
            }
        },
        error: function (xhr, status, error) {
            console.error('Like error:', error);
        }
    });
}

// Toggle Comments
function toggleComments(postId) {
    var commentsSection = $('#comments-' + postId);

    if (commentsSection.is(':hidden')) {
        commentsSection.slideDown(400);
        loadComments(postId);
    } else {
        commentsSection.slideUp(400);
    }
}

// Load Comments - FIXED VERSION
function loadComments(postId) {
    $.ajax({
        url: '/Home/GetComments',
        type: 'GET',
        data: { postId: postId },
        success: function (data) {
            if (data.success) {
                var commentsList = $('#comments-list-' + postId);
                commentsList.html('');

                data.comments.forEach(function (comment) {
                    var profileImg = comment.ProfileImageUrl && comment.ProfileImageUrl !== ''
                        ? comment.ProfileImageUrl
                        : '/Content/images/default-avatar.png';

                    var commentHtml = '<div class="comment-item" id="comment-' + comment.CommentId + '">' +
                        '<img src="' + profileImg + '" alt="' + comment.FullName + '" class="profile-pic-small" ' +
                        'onerror="this.onerror=null;this.src=\'/Content/images/default-avatar.png\';">' +
                        '<div class="comment-content">' +
                        '<div class="comment-header">' +
                        '<strong>' + comment.FullName + '</strong>' +
                        '<span class="comment-time">' + comment.TimeAgo + '</span>' +
                        '</div>' +
                        '<p>' + comment.CommentText + '</p>' +
                        '</div>';

                    if (comment.IsOwner) {
                        commentHtml += '<button onclick="deleteComment(' + comment.CommentId + ', ' + postId + ')" class="delete-comment">×</button>';
                    }

                    commentHtml += '</div>';
                    commentsList.append(commentHtml);
                });
            }
        },
        error: function (xhr, status, error) {
            console.error('Load comments error:', error);
        }
    });
}

// Add Comment
function addComment(postId) {
    var input = $('#comment-input-' + postId);
    var commentText = input.val().trim();

    if (!commentText) {
        alert('Please enter a comment');
        return;
    }

    $.ajax({
        url: '/Home/AddComment',
        type: 'POST',
        data: { postId: postId, commentText: commentText },
        success: function (data) {
            if (data.success) {
                input.val('');
                loadComments(postId);

                var commentCount = $('#comment-count-' + postId);
                var currentCount = parseInt(commentCount.text().match(/\d+/)[0]);
                commentCount.html('💬 ' + (currentCount + 1) + ' comments');
            }
        },
        error: function (xhr, status, error) {
            console.error('Add comment error:', error);
            alert('Error adding comment. Please try again.');
        }
    });
}

// Delete Comment
function deleteComment(commentId, postId) {
    if (!confirm('Delete this comment?')) return;

    $.ajax({
        url: '/Home/DeleteComment',
        type: 'POST',
        data: { commentId: commentId },
        success: function (data) {
            if (data.success) {
                $('#comment-' + commentId).fadeOut(300, function () {
                    $(this).remove();
                });

                var commentCount = $('#comment-count-' + postId);
                var currentCount = parseInt(commentCount.text().match(/\d+/)[0]);
                commentCount.html('💬 ' + (currentCount - 1) + ' comments');
            }
        },
        error: function (xhr, status, error) {
            console.error('Delete comment error:', error);
        }
    });
}

// Delete Post
function deletePost(postId) {
    if (!confirm('Delete this post?')) return;

    $.ajax({
        url: '/Home/DeletePost',
        type: 'POST',
        data: { postId: postId },
        success: function (data) {
            if (data.success) {
                $('#post-' + postId).fadeOut(500, function () {
                    $(this).remove();
                });
            }
        },
        error: function (xhr, status, error) {
            console.error('Delete post error:', error);
        }
    });
}

// Share Post
function sharePost(postId) {
    alert('🎉 Share functionality coming soon! Post ID: ' + postId);
}

// Follow/Unfollow User WITH NOTIFICATION
function toggleFollow(userId, buttonElement) {
    $.ajax({
        url: '/Home/ToggleFollow',
        type: 'POST',
        data: { userId: userId },
        success: function (data) {
            if (data.success) {
                if (data.following) {
                    $(buttonElement).text('✓ Following');
                    $(buttonElement).addClass('following');

                    // Add notification if function exists (from _Layout)
                    if (typeof window.addFollowNotification === 'function') {
                        // Get user info from button's parent
                        var userCard = $(buttonElement).closest('.user-suggestion');
                        var username = userCard.find('h5').text();
                        var profileImage = userCard.find('a').text(); // Get initials

                        window.addFollowNotification(username, '/Content/images/default-avatar.png');
                    }
                } else {
                    $(buttonElement).text('+ Follow');
                    $(buttonElement).removeClass('following');
                }
            }
        },
        error: function (xhr, status, error) {
            console.error('Toggle follow error:', error);
        }
    });
}

// Load Suggested Users - FIXED VERSION WITH INITIALS
function loadSuggestedUsers() {
    console.log('Loading suggested users...');

    $.ajax({
        url: '/Home/GetSuggestedUsers',
        type: 'GET',
        success: function (data) {
            console.log('Response:', data);

            if (data.success && data.users && data.users.length > 0) {
                var container = $('#suggested-users');
                container.html('');

                data.users.forEach(function (user) {
                    // Get user initials (first letters of name)
                    var nameParts = user.FullName.split(' ');
                    var initials = '';
                    if (nameParts.length >= 2) {
                        initials = nameParts[0][0] + nameParts[1][0];
                    } else {
                        initials = nameParts[0][0] + (nameParts[0][1] || '');
                    }
                    initials = initials.toUpperCase();

                    var userHtml = '<div class="user-suggestion">' +
                        '<div class="user-info">' +
                       
                        initials +
                        '</a>' +
                        '<div class="user-details">' +
                        '<h5>' + user.FullName + '</h5>' +
                        '<p>@' + user.UserName + '</p>' +
                        '</div>' +
                        '</div>' +
                        '<button class="btn-follow" onclick="toggleFollow(' + user.UserId + ', this)">+ Follow</button>' +
                        '</div>';
                    container.append(userHtml);
                });

                console.log('✅ Loaded ' + data.users.length + ' users');
            } else {
                $('#suggested-users').html('<p style="color: #94a3b8; text-align: center; padding: 20px;">No suggestions available</p>');
                console.log('No users found');
            }
        },
        error: function (xhr, status, error) {
            console.error('❌ Load suggested users error:', error);
            console.error('Status:', status);
            console.error('Response:', xhr.responseText);
            $('#suggested-users').html('<p style="color: #ef4444; text-align: center; padding: 20px;">Error loading suggestions</p>');
        }
    });
}

// Load on page ready
$(document).ready(function () {
    console.log('✅ jQuery loaded successfully');
    loadSuggestedUsers();

    // Add parallax effect on scroll
    $(window).scroll(function () {
        var scroll = $(window).scrollTop();
        $('.particles .particle').each(function (index) {
            $(this).css('transform', 'translateY(' + (scroll * (0.5 + index * 0.1)) + 'px)');
        });
    });
});