
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;  // �V�[���؂�ւ��ɕK�v

public class TemporaryPlayer : MonoBehaviour
{
    // �ړ����x
    [SerializeField] private float moveSpeed = 5f;

    // Rigidbody2D
    private Rigidbody2D rb;

    // �ړ�����
    private float moveInput;


    // �����𒲂ׂ��鋗��
    [SerializeField] private float interactDistance = 2f;

    // ���ׂ��錚��
    private Building nearbyBuilding;


    // ���ׂ��Ƃ��ɕ\�����郁�b�Z�[�W
    private string message = "";

    // ���b�Z�[�W�̕\������
    private float messageTimer = 0f;



    // �ő�HP
    [SerializeField] private int maxHP = 100;

    // ���݂�HP
    private int currentHP = 100;



    // ����j���[�̃I�u�W�F�N�g
    [SerializeField] private GameObject homeMenu;

    // ����j���[���J���Ă��邩
    private bool isHomeMenuOpen = false;

    // ���j���[�̑I��ԍ�
    private int homeMenuSelect = 0;


    // �����ꃁ�j���[�̃I�u�W�F�N�g
    [SerializeField] private GameObject cookingMenu;

    // �����ꃁ�j���[���J���Ă��邩
    private bool isCookingMenuOpen = false;


    // �X�e�[�W�I����ʂ̊Ǘ�
    [SerializeField] private StageSelectManager stageSelectManager;



    // ������
    private void Start()
    {
        // Rigidbody2D���擾
        rb = GetComponent<Rigidbody2D>();

        // ����j���[���ŏ��͔�\���ɂ���
        homeMenu.SetActive(false);

        // �����ꃁ�j���[���ŏ��͔�\���ɂ���
        cookingMenu.SetActive(false);
    }

    // �L�[����
    private void Update()
    {
        moveInput = 0f;

        // ���ړ�
        if (Keyboard.current.leftArrowKey.isPressed ||
            Keyboard.current.aKey.isPressed)
        {
            moveInput = -1f;
        }

        // �E�ړ�
        if (Keyboard.current.rightArrowKey.isPressed ||
            Keyboard.current.dKey.isPressed)
        {
            moveInput = 1f;
        }

        // �߂��Ɍ��������邩�m�F
        CheckNearbyBuilding();

        // E�L�[�������ꂽ���m�F
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            // �߂��Ɍ��������邩�m�F
            if (nearbyBuilding != null)
            {
                // �����̖��O���擾
                string name = nearbyBuilding.GetBuildingName();

                // �������Ƃɏ����𕪂���
                if (name == "Home")
                {
                    // ���j���[�̊J��؂�ւ���
                    isHomeMenuOpen = !isHomeMenuOpen;

                    // �ŏ��͉񕜂�I��
                    homeMenuSelect = 0;

                    // HomeMenu�̕\����؂�ւ���
                    homeMenu.SetActive(isHomeMenuOpen);
                }
                else if (name == "CookingPlace")
                {
                    // �F�B�̍���������V�[���ֈړ�
                    SceneManager.LoadScene("SelecScene");
                }
                else if (name == "BulletinBoard")
                {
                    // �X�e�[�W�I����ʂ��J��
                    stageSelectManager.OpenStageSelect();
                }
                else
                {
                    message = "�m��Ȃ������F" + name;
                }

                // ���b�Z�[�W�̕\�����Ԃ�ݒ�
                messageTimer = 3f;
            }
        }

        // ���b�Z�[�W���\������Ă����
        if (messageTimer > 0f)
        {
            // �o�ߎ��ԕ��^�C�}�[�����炷
            messageTimer -= Time.deltaTime;
        }

        // �^�C�}�[���I��������
        if (messageTimer <= 0f)
        {
            // ���b�Z�[�W������
            message = "";
        }

        // HomeMenuOpen���J���Ă���ꍇ
        if (isHomeMenuOpen)
        {
            // ���j���[����̏���

            // Esc�L�[�ŕ���
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                // ���j���[�����
                isHomeMenuOpen = false;
                // �\��������
                homeMenu.SetActive(false);
            }
        }

        // CookingMenu���J���Ă���ꍇ
        if (isCookingMenuOpen)
        {
            // Esc�L�[�ŕ���
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                // ���j���[�����
                isCookingMenuOpen = false;
                // �\��������
                cookingMenu.SetActive(false);
            }
        }

    }

    // �ړ�����
    private void FixedUpdate()
    {
        // HomeMenu��CookingMenu���J���Ă����
        if (isHomeMenuOpen || isCookingMenuOpen)
        {
            // ���ړ����~�߂�
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }
        else
        {
            // �ʏ�̈ړ�
            rb.linearVelocity = new Vector2(
                moveInput * moveSpeed,
                rb.linearVelocity.y
            );
        }
    }

    // �߂��ɂ��錚����T��
    private void CheckNearbyBuilding()
    {
        // �߂��̌�������U���Z�b�g
        nearbyBuilding = null;

        // �v���C���[�̎��͂ɂ���Collider���擾
        Collider2D[] colliders = Physics2D.OverlapCircleAll(
            transform.position,
            interactDistance
        );

        // ��������Collider������m�F
        foreach (Collider2D col in colliders)
        {
            // Collider�ɕt���Ă���Building���擾
            Building building = col.GetComponent<Building>();

            // Building�����������ꍇ
            if (building != null)
            {
                // ���ׂ��錚���Ƃ��ĕۑ�
                nearbyBuilding = building;
                break;
            }
        }
    }

    // ���ׂ�ē���\��
    private void OnGUI()
    {
        // �߂��Ɍ���������ꍇ
        if (nearbyBuilding != null)
        {
            GUI.Label(
                new Rect(20, 20, 300, 40),
                "E�L�[�F���ׂ�" + nearbyBuilding.GetBuildingName()
            );
        }

        // ���j���[���J���Ă���ꍇ
        if (isHomeMenuOpen || isCookingMenuOpen)
        {
            // ����ē���\��
            GUI.Label(
                new Rect(20, 100, 300, 40),
                "Esc�L�[�ŕ���"
            );
        }

        // ���b�Z�[�W������ꍇ
        if (message != "")
        {
            GUI.Label(
                new Rect(20, 60, 400, 40),
                message
            );
        }
    }

    // HP���񕜂���
    public void RecoverHP(int amount)
    {
        // HP����
        currentHP += amount;

        // �ő�HP�𒴂��Ȃ��悤�ɂ���
        if (currentHP > maxHP)
        {
            currentHP = maxHP;
        }

        // �񕜌��ʂ�\��
        message = amount + "�񕜂����I ���݂�HP�F" + currentHP;

        // ���b�Z�[�W��3�b�\��
        messageTimer = 3f;
    }

}